import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRouteSnapshot, PartialMatchRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { estVisiteur, exigeConnexion, exigeDeconnexion, exigeRole, exigeUnSite, exigeVerrouillage, intercepteurJeton } from './authentification';
import { ReferentielApi } from './api/referentiel-api';
import { Session } from './session';

describe('Session et intercepteur', () => {
  let http: HttpClient;
  let serveur: HttpTestingController;
  let session: Session;

  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([intercepteurJeton])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    serveur = TestBed.inject(HttpTestingController);
    session = TestBed.inject(Session);
  });

  afterEach(() => serveur.verify());

  async function connecter(): Promise<void> {
    const connexion = session.connecter('awa@shwo.cm', 'Secretaire2026');
    const demain = new Date(Date.now() + 86_400_000).toISOString();
    serveur.expectOne('/api/auth/connexion').flush({ valeur: 'jeton-abc', expiration: demain });
    await Promise.resolve();
    const moi = serveur.expectOne('/api/auth/moi');
    expect(moi.request.headers.get('Authorization')).toBe('Bearer jeton-abc');
    moi.flush({ id: '1', email: 'awa@shwo.cm', role: 'Secretaire', siteId: 'site-akwa' });
    await connexion;
  }

  it('se connecte avec le jeton d’identité Google, puis garde la session comme avec un mot de passe', async () => {
    const connexion = session.connecterAvecGoogle('jeton-google');
    const demain = new Date(Date.now() + 86_400_000).toISOString();
    const requete = serveur.expectOne('/api/auth/google');
    expect(requete.request.body).toEqual({ jetonGoogle: 'jeton-google' });
    requete.flush({ valeur: 'jeton-abc', expiration: demain });
    await Promise.resolve();
    serveur.expectOne('/api/auth/moi').flush({ id: '1', email: 'awa@shwo.cm', role: 'Secretaire', siteId: 'site-akwa' });
    await connexion;

    expect(session.estConnecte()).toBe(true);
    expect(sessionStorage.getItem('shwo.session')).toContain('jeton-abc');
  });

  it('ne déconnecte pas quand Google est refusé (401) : l’erreur s’affiche sur la page de connexion', async () => {
    const navigation = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const connexion = session.connecterAvecGoogle('jeton-google');
    serveur.expectOne('/api/auth/google').flush(
      { title: 'non-autorise', status: 401, detail: 'Aucun compte Shwo actif ne correspond à ce compte Google.' },
      { status: 401, statusText: 'Unauthorized' },
    );

    await expect(connexion).rejects.toBeTruthy();
    expect(navigation).not.toHaveBeenCalled();
  });

  it('garde l’utilisateur et le jeton après la connexion, dans le sessionStorage', async () => {
    await connecter();
    expect(session.estConnecte()).toBe(true);
    expect(session.utilisateur()?.role).toBe('Secretaire');
    expect(sessionStorage.getItem('shwo.session')).toContain('jeton-abc');
  });

  it('ajoute le jeton aux appels de l’API', async () => {
    await connecter();
    http.get('/api/langues').subscribe();
    expect(serveur.expectOne('/api/langues').request.headers.get('Authorization')).toBe('Bearer jeton-abc');
  });

  it('n’envoie jamais le jeton à un autre site que l’API', async () => {
    await connecter();
    http.get('https://tuiles.exemple.org/carte.png').subscribe();
    expect(serveur.expectOne('https://tuiles.exemple.org/carte.png').request.headers.has('Authorization')).toBe(false);
  });

  it('déconnecte et renvoie vers la connexion si l’API répond 401', async () => {
    await connecter();
    const naviguer = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http.get('/api/langues').subscribe({ error: () => undefined });
    serveur.expectOne('/api/langues').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(session.estConnecte()).toBe(false);
    expect(sessionStorage.getItem('shwo.session')).toBeNull();
    expect(naviguer).toHaveBeenCalledWith(['/connexion']);
  });

  it('ne considère pas un jeton expiré comme une connexion', () => {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'vieux', expiration: '2020-01-01T00:00:00Z' },
        utilisateur: { id: '1', email: 'a@b.cm', role: 'Directeur', siteId: null },
      }),
    );
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    expect(TestBed.inject(Session).estConnecte()).toBe(false);
  });
});

describe('Garde par rôle', () => {
  function ouvrirAvecLeRole(role: 'Directeur' | 'Secretaire' | 'Enseignant') {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: '1', email: 'a@b.cm', role, siteId: 's1' },
      }),
    );
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    const garde = exigeRole('Directeur', 'Secretaire');
    return TestBed.runInInjectionContext(() => garde({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot));
  }

  afterEach(() => sessionStorage.clear());

  it('laisse passer un rôle autorisé', () => {
    expect(ouvrirAvecLeRole('Secretaire')).toBe(true);
  });

  it('renvoie un autre rôle vers l’accueil au lieu d’afficher une page qui répondrait 403', () => {
    const resultat = ouvrirAvecLeRole('Enseignant');
    expect(resultat).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(resultat as UrlTree)).toBe('/');
  });
});

describe('Verrouillage', () => {
  let serveur: HttpTestingController;
  let session: Session;
  let naviguer: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'jeton-abc', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: '1', email: 'awa@shwo.cm', role: 'Secretaire', siteId: 'site-akwa' },
      }),
    );
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(withInterceptors([intercepteurJeton])), provideHttpClientTesting()],
    });
    serveur = TestBed.inject(HttpTestingController);
    session = TestBed.inject(Session);
    naviguer = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
  });

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  function garder(garde: typeof exigeConnexion, url = '/apprenants') {
    const resultat = TestBed.runInInjectionContext(() =>
      garde({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );
    return resultat instanceof UrlTree ? TestBed.inject(Router).serializeUrl(resultat) : resultat;
  }

  it('oublie le jeton mais garde le compte, et ouvre l’écran de verrouillage', () => {
    session.verrouiller('/apprenants');

    expect(session.estConnecte()).toBe(false);
    expect(session.estVerrouillee()).toBe(true);
    expect(session.utilisateur()?.email).toBe('awa@shwo.cm');
    expect(sessionStorage.getItem('shwo.session')).not.toContain('jeton-abc');
    expect(naviguer).toHaveBeenCalledWith(['/verrouillage'], { queryParams: { retour: '/apprenants' } });
  });

  /** Comme un F5 : une nouvelle Session relit le sessionStorage. */
  function recharger(): Session {
    TestBed.resetTestingModule();
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    return TestBed.inject(Session);
  }

  describe('après un rechargement de la page', () => {
    beforeEach(() => vi.useFakeTimers({ toFake: ['Date'] }));
    afterEach(() => vi.useRealTimers());

    it('reste verrouillée pendant les 10 minutes qui suivent le verrouillage', () => {
      vi.setSystemTime(new Date('2027-05-20T09:00:00Z'));
      session.verrouiller('/');

      vi.setSystemTime(new Date('2027-05-20T09:09:59Z'));
      const rechargee = recharger();

      expect(rechargee.estVerrouillee()).toBe(true);
      expect(rechargee.utilisateur()?.email).toBe('awa@shwo.cm');
    });

    it('ferme la session au-delà de 10 minutes : on repart de la page de connexion', () => {
      vi.setSystemTime(new Date('2027-05-20T09:00:00Z'));
      session.verrouiller('/');

      vi.setSystemTime(new Date('2027-05-20T09:10:01Z'));
      const rechargee = recharger();

      expect(rechargee.estVerrouillee()).toBe(false);
      expect(rechargee.utilisateur()).toBeNull();
      expect(sessionStorage.getItem('shwo.session')).toBeNull();
      expect(garder(exigeConnexion)).toBe('/connexion?retour=%2Fapprenants');
    });

    it('ferme aussi une session verrouillée sans date, enregistrée avant cette règle', () => {
      sessionStorage.setItem(
        'shwo.session',
        JSON.stringify({ jeton: null, utilisateur: { id: '1', email: 'awa@shwo.cm', role: 'Secretaire', siteId: 'site-akwa' }, verrouillee: true }),
      );

      expect(recharger().utilisateur()).toBeNull();
    });
  });

  it('se déverrouille avec le seul mot de passe, sur le compte déjà connu', async () => {
    session.verrouiller('/');
    const deverrouillage = session.deverrouiller('Secretaire2026');

    const connexion = serveur.expectOne('/api/auth/connexion');
    expect(connexion.request.body).toEqual({ email: 'awa@shwo.cm', motDePasse: 'Secretaire2026' });
    connexion.flush({ valeur: 'jeton-neuf', expiration: new Date(Date.now() + 86_400_000).toISOString() });
    await Promise.resolve();
    serveur.expectOne('/api/auth/moi').flush({ id: '1', email: 'awa@shwo.cm', role: 'Secretaire', siteId: 'site-akwa' });
    await deverrouillage;

    expect(session.estConnecte()).toBe(true);
    expect(session.estVerrouillee()).toBe(false);
    expect(session.jeton()).toBe('jeton-neuf');
  });

  it('envoie une page de l’application vers l’écran de verrouillage, pas vers la connexion', () => {
    session.verrouiller('/');
    expect(garder(exigeConnexion)).toBe('/verrouillage?retour=%2Fapprenants');
  });

  it('ne montre la page d’accueil publique qu’à un visiteur : ni connecté, ni verrouillé', () => {
    const visiteur = () => TestBed.runInInjectionContext(() => estVisiteur({}, [], {} as PartialMatchRouteSnapshot));

    expect(visiteur()).toBe(false);
    session.verrouiller('/');
    expect(visiteur()).toBe(false);
    session.deconnecter();
    expect(visiteur()).toBe(true);
  });

  it('n’ouvre l’écran de verrouillage que pour une session verrouillée', () => {
    expect(garder(exigeVerrouillage)).toBe('/');
    session.verrouiller('/');
    expect(garder(exigeVerrouillage)).toBe(true);
    session.deconnecter();
    expect(garder(exigeVerrouillage)).toBe('/connexion');
  });

  it('renvoie la page de connexion vers le verrouillage tant que la session est verrouillée', () => {
    session.verrouiller('/');
    expect(garder(exigeDeconnexion)).toBe('/verrouillage');
  });

  it('se déconnecter depuis le verrouillage oublie aussi le compte', () => {
    session.verrouiller('/');
    session.deconnecter();
    expect(session.estVerrouillee()).toBe(false);
    expect(session.utilisateur()).toBeNull();
    expect(sessionStorage.getItem('shwo.session')).toBeNull();
  });
});

describe('exigeUnSite', () => {
  async function garder(charger: () => Promise<unknown>) {
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: ReferentielApi, useValue: { charger } }] });
    return TestBed.runInInjectionContext(() => exigeUnSite({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot));
  }

  it('ramène à l’accueil un centre sans site, et laisse passer les autres', async () => {
    const vide = await garder(() => Promise.resolve({ sites: [], langues: [], tarifs: [] }));
    expect((vide as UrlTree).toString()).toBe('/');

    TestBed.resetTestingModule();
    expect(await garder(() => Promise.resolve({ sites: [{ id: 's1' }], langues: [], tarifs: [] }))).toBe(true);
  });

  it('laisse la page dire son erreur quand la liste des sites ne répond pas', async () => {
    expect(await garder(() => Promise.reject(new Error('réseau coupé')))).toBe(true);
  });
});
