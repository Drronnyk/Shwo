import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { provideRouter, Router } from '@angular/router';
import { PageApprenants, Role } from '../../core/modeles';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { Notifications } from '../../core/notifications';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { ListeApprenants } from './liste';

const PAGE: PageApprenants = {
  apprenants: [
    {
      id: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', email: 'aicha@gmail.com', siteId: 's1',
      formations: [{ inscriptionId: 'i1', langueId: 'l1', niveau: 'B1' }], situation: 'EnRetard', resteAPayer: 45000,
    },
    {
      id: 'a2', nom: 'Essomba', prenom: 'Jean', telephone: '+237699887766', email: null, siteId: 's1',
      formations: [], situation: 'SansInscription', resteAPayer: 0,
    },
  ],
  page: 1, taille: 15, totalFiltre: 32, nombreDePages: 3,
  indicateurs: { total: 32, inscrits: 20, enRetard: 4, sansInscription: 12 },
};

describe('Liste des apprenants', () => {
  let serveur: HttpTestingController;

  async function ouvrir(role: Role, entrees: Record<string, string> = {}) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId: role === 'Directeur' ? null : 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'apprenants', component: ListeApprenants }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: LOCALE_ID, useValue: 'fr' },
      ],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ListeApprenants);
    for (const [cle, valeur] of Object.entries(entrees)) {
      fixture.componentRef.setInput(cle, valeur);
    }
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([{ id: 'l1', nom: 'Anglais', code: 'en' }]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    return { fixture, element, attendre };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('charge la première page du site avec 15 lignes, et affiche lignes et indicateurs', async () => {
    const { element, attendre } = await ouvrir('Secretaire');
    const requete = serveur.expectOne((r) => r.url === '/api/apprenants/liste');
    expect(requete.request.params.get('siteId')).toBe('s1');
    expect(requete.request.params.get('page')).toBe('1');
    expect(requete.request.params.get('taille')).toBe('15');
    requete.flush(PAGE);
    await attendre();

    const lignes = Array.from(element.querySelectorAll('tbody tr')).map((l) => l.textContent ?? '');
    expect(lignes[0]).toContain('Aïcha Mbarga');
    expect(lignes[0]).toContain('Anglais B1');
    expect(lignes[0]).toContain('En retard');
    expect(lignes[1]).toContain('Sans inscription');
    expect(element.querySelector('.indicateurs')!.textContent).toContain('32');
    expect(element.textContent).toContain('1 à 15 sur 32');
  });

  it('montre les colonnes utiles au guichet, sans le reste à payer', async () => {
    const { element, attendre } = await ouvrir('Secretaire');
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush(PAGE);
    await attendre();

    const colonnes = Array.from(element.querySelectorAll('thead th')).map((t) => t.textContent!.trim());
    expect(colonnes).toEqual(['Apprenant', 'Téléphone', 'Formations en cours', 'Situation', 'Actions']);
    expect(element.querySelector('tbody')!.textContent).not.toContain('45');
  });

  it('demande la page, la taille et les filtres lus dans l’adresse', async () => {
    await ouvrir('Secretaire', { page: '2', taille: '25', q: 'mba', situation: 'EnRetard' });
    const requete = serveur.expectOne((r) => r.url === '/api/apprenants/liste');
    expect(requete.request.params.get('page')).toBe('2');
    expect(requete.request.params.get('taille')).toBe('25');
    expect(requete.request.params.get('q')).toBe('mba');
    expect(requete.request.params.get('situation')).toBe('EnRetard');
    requete.flush({ ...PAGE, page: 2, taille: 25 });
  });

  it('montre les archivés au directeur seul, qui les remet dans la liste', async () => {
    const archive = { ...PAGE.apprenants[1], situation: 'Archive' as const };
    const { element, attendre } = await ouvrir('Directeur', { situation: 'Archive' });
    const requete = serveur.expectOne((r) => r.url === '/api/apprenants/liste');
    expect(requete.request.params.get('situation')).toBe('Archive');
    requete.flush({ ...PAGE, apprenants: [archive], totalFiltre: 1, nombreDePages: 1 });
    await attendre();
    expect(element.querySelector('option[value="Archive"]')!.textContent).toBe('Archivés');

    element.querySelector<HTMLButtonElement>('tbody .menu-ligne__bouton')!.click();
    await attendre();
    const choix = Array.from(element.querySelectorAll<HTMLElement>('tbody [role="menuitem"]'));
    expect(choix.map((c) => c.textContent!.trim())).toEqual(['Voir la fiche', 'Remettre dans la liste']);
    choix[1].click();
    serveur.expectOne({ method: 'DELETE', url: '/api/apprenants/a2/archivage' }).flush({ id: 'a2' });
    await attendre();
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush({ ...PAGE, apprenants: [] });
    await attendre();
    expect(TestBed.inject(Notifications).liste()[0].message).toBe('Jean Essomba est de nouveau dans la liste.');
  });

  it('ne propose pas les archivés à la secrétaire', async () => {
    const { element } = await ouvrir('Secretaire');
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush(PAGE);
    expect(element.querySelector('option[value="Archive"]')).toBeNull();
  });

  it('change de taille de page en revenant à la première page', async () => {
    const { element, attendre } = await ouvrir('Secretaire', { page: '3' });
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush({ ...PAGE, page: 3 });
    await attendre();
    const router = TestBed.inject(Router);
    const navigation = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const choix = element.querySelector<HTMLSelectElement>('#taille')!;
    choix.value = '50';
    choix.dispatchEvent(new Event('change'));

    expect(navigation).toHaveBeenCalledWith([], expect.objectContaining({ queryParams: expect.objectContaining({ taille: 50, page: null }) }));
  });

  describe('menu ⋮ de chaque ligne', () => {
    // jsdom ne sait pas ouvrir une boîte de dialogue modale : on imite le navigateur.
    beforeAll(() => {
      HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
        this.setAttribute('open', '');
      };
      HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
        this.removeAttribute('open');
        this.dispatchEvent(new Event('close'));
      };
    });

    async function ouvrirLeMenu(role: Role) {
      const vue = await ouvrir(role);
      serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush(PAGE);
      await vue.attendre();
      const premiereLigne = vue.element.querySelector('tbody tr')!;
      premiereLigne.querySelector<HTMLButtonElement>('.menu-ligne__bouton')!.click();
      vue.fixture.detectChanges();
      const choix = () => Array.from(premiereLigne.querySelectorAll<HTMLElement>('[role="menuitem"]'));
      return { ...vue, premiereLigne, choix };
    }

    it('nomme le bouton de chaque ligne d’après l’apprenant', async () => {
      const { premiereLigne } = await ouvrirLeMenu('Secretaire');
      expect(premiereLigne.querySelector('.menu-ligne__bouton')!.getAttribute('aria-label')).toBe('Actions pour Aïcha Mbarga');
    });

    it('propose Voir et Modifier à la secrétaire, mais pas Archiver', async () => {
      const { choix } = await ouvrirLeMenu('Secretaire');
      expect(choix().map((c) => c.textContent!.trim())).toEqual(['Voir la fiche', 'Modifier']);
      // La fiche s'ouvre en panneau par-dessus la liste ; « Modifier » l'ouvre en modification.
      const fiche = TestBed.inject(FicheOuverte);
      choix()[0].click();
      expect(fiche.demande()).toEqual({ type: 'apprenant', id: 'a1', edition: false });
      choix()[1].click();
      expect(fiche.demande()).toEqual({ type: 'apprenant', id: 'a1', edition: true });
    });

    it('ne propose que Voir à l’enseignant', async () => {
      const { choix } = await ouvrirLeMenu('Enseignant');
      expect(choix().map((c) => c.textContent!.trim())).toEqual(['Voir la fiche']);
    });

    it('laisse le directeur archiver après confirmation, puis recharge la liste', async () => {
      const { choix, attendre } = await ouvrirLeMenu('Directeur');
      const popup = monterConfirmation();
      expect(choix().map((c) => c.textContent!.trim())).toEqual(['Voir la fiche', 'Modifier', 'Archiver']);

      choix()[2].click();
      await popup.attendre();
      expect(popup.texte()).toContain('Êtes-vous sûr de vouloir archiver Aïcha Mbarga ?');

      await popup.valider();
      const requete = serveur.expectOne('/api/apprenants/a1/archivage');
      expect(requete.request.method).toBe('POST');
      requete.flush({ id: 'a1' });
      await attendre();

      serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush({ ...PAGE, apprenants: [PAGE.apprenants[1]] });
      await attendre();
      expect(popup.ouvert()).toBe(false);
      expect(TestBed.inject(Notifications).liste()[0].message).toBe('Fiche de Aïcha Mbarga archivée.');
    });

    it('affiche dans la confirmation la raison d’un refus, sans fermer', async () => {
      const { choix } = await ouvrirLeMenu('Directeur');
      const popup = monterConfirmation();
      choix()[2].click();
      await popup.attendre();
      await popup.valider();
      serveur.expectOne('/api/apprenants/a1/archivage').flush(
        { title: 'conflit', detail: 'Aïcha Mbarga a encore une formation en cours : terminez-la avant de l’archiver.' },
        { status: 409, statusText: 'Conflict' },
      );
      await popup.attendre();

      expect(popup.ouvert()).toBe(true);
      expect(popup.texte()).toContain('formation en cours');
    });
  });

  it('montre le bouton Nouvel apprenant à la secrétaire, pas à l’enseignant', async () => {
    const secretaire = await ouvrir('Secretaire');
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush(PAGE);
    const nouveau = secretaire.element.querySelector<HTMLButtonElement>('.actions button:last-child')!;
    expect(nouveau.textContent).toContain('Nouvel apprenant');
    nouveau.click();
    expect(TestBed.inject(FicheOuverte).demande()).toEqual({ type: 'apprenant', id: null, edition: false });
    serveur.verify();
    sessionStorage.clear();
    TestBed.resetTestingModule();

    const enseignant = await ouvrir('Enseignant');
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush(PAGE);
    expect(enseignant.element.querySelector('.actions')!.textContent).not.toContain('Nouvel apprenant');
  });
});
