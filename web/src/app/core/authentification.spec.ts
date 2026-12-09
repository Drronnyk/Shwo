import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { exigeRole, intercepteurJeton } from './authentification';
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
