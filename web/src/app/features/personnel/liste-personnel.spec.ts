import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { provideRouter } from '@angular/router';
import { MembrePersonnel, PagePersonnel } from '../../core/modeles';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { Notifications } from '../../core/notifications';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { ListePersonnel } from './liste-personnel';

const ESTHER: MembrePersonnel = {
  id: 'm1', nom: 'Ngo Bayiha', prenom: 'Esther', telephone: '+237677123456', email: 'esther@gmail.com',
  role: 'Enseignant', siteId: 's1', languesEnseignees: ['l1', 'l2'], arriveLe: '2027-05-20T09:30:00Z', actif: true,
};
const PAUL: MembrePersonnel = {
  id: 'm2', nom: 'Tchoumi', prenom: 'Paul', telephone: '+237699887766', email: null,
  role: 'Directeur', siteId: null, languesEnseignees: [], arriveLe: '2027-01-02T08:00:00Z', actif: true,
};
const ANNE: MembrePersonnel = { ...ESTHER, id: 'm3', nom: 'Fouda', prenom: 'Anne', role: 'Secretaire', languesEnseignees: [], actif: false };

const PAGE: PagePersonnel = {
  membres: [ESTHER, PAUL, ANNE],
  page: 1, taille: 15, totalFiltre: 3, nombreDePages: 1,
  indicateurs: { total: 3, secretaires: 1, enseignants: 1, desactives: 1 },
};

describe('Liste du personnel', () => {
  let serveur: HttpTestingController;

  beforeAll(() => {
    // jsdom ne sait pas ouvrir une boîte de dialogue modale : on imite le navigateur.
    HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    };
    HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
      this.removeAttribute('open');
      this.dispatchEvent(new Event('close'));
    };
  });

  async function ouvrir(entrees: Record<string, string> = {}) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'd@shwo.cm', role: 'Directeur', siteId: null },
      }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'personnel', component: ListePersonnel }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: LOCALE_ID, useValue: 'fr' },
      ],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ListePersonnel);
    for (const [cle, valeur] of Object.entries(entrees)) {
      fixture.componentRef.setInput(cle, valeur);
    }
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([
      { id: 's1', nom: 'Akwa', ville: 'Douala' },
      { id: 's2', nom: 'Bastos', ville: 'Yaoundé' },
    ]);
    serveur.expectOne('/api/langues').flush([
      { id: 'l1', nom: 'Anglais', code: 'en' },
      { id: 'l2', nom: 'Allemand', code: 'de' },
    ]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    return { fixture, element, attendre };
  }

  async function ouvrirAvecLaListe(entrees: Record<string, string> = {}) {
    const vue = await ouvrir(entrees);
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PAGE);
    await vue.attendre();
    const ligne = (n: number) => vue.element.querySelectorAll('tbody tr')[n];
    const ouvrirLeMenu = (n: number) => {
      ligne(n).querySelector<HTMLButtonElement>('.menu-ligne__bouton')!.click();
      vue.fixture.detectChanges();
      return Array.from(ligne(n).querySelectorAll<HTMLElement>('[role="menuitem"]'));
    };
    return { ...vue, ligne, ouvrirLeMenu };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('charge le personnel du site affiché, avec le poste, les langues et les indicateurs', async () => {
    const vue = await ouvrir();
    const requete = serveur.expectOne((r) => r.url === '/api/personnel/liste');
    expect(requete.request.params.get('siteId')).toBe('s1');
    expect(requete.request.params.get('taille')).toBe('15');
    requete.flush(PAGE);
    await vue.attendre();

    const lignes = Array.from(vue.element.querySelectorAll('tbody tr')).map((l) => l.textContent ?? '');
    expect(lignes[0]).toContain('Esther Ngo Bayiha');
    expect(lignes[0]).toContain('Anglais, Allemand');
    expect(lignes[1]).toContain('Tous les sites');
    expect(lignes[2]).toContain('Secrétaire');
    expect(lignes[2]).toContain('Désactivé');
    const colonnes = Array.from(vue.element.querySelectorAll('thead th')).map((t) => t.textContent!.trim());
    expect(colonnes).toEqual(['Membre', 'Téléphone', 'Poste', 'Statut', 'Actions']);
    const nouveau = vue.element.querySelector<HTMLButtonElement>('.actions button:last-child')!;
    expect(nouveau.textContent).toContain('Nouveau membre');
    nouveau.click();
    expect(TestBed.inject(FicheOuverte).demande()).toEqual({ type: 'membre', id: null, edition: false });
  });

  it('envoie le poste et le statut lus dans l’adresse', async () => {
    await ouvrir({ role: 'Enseignant', statut: 'Desactive', q: 'ngo' });
    const requete = serveur.expectOne((r) => r.url === '/api/personnel/liste');
    expect(requete.request.params.get('role')).toBe('Enseignant');
    expect(requete.request.params.get('statut')).toBe('Desactive');
    expect(requete.request.params.get('q')).toBe('ngo');
    requete.flush(PAGE);
  });

  it('propose Voir, Modifier, Changer le rôle ou le site et Désactiver pour un membre actif', async () => {
    const { ouvrirLeMenu } = await ouvrirAvecLaListe();
    const choix = ouvrirLeMenu(0);
    expect(choix.map((c) => c.textContent!.trim())).toEqual(['Voir la fiche', 'Modifier', 'Changer le rôle ou le site', 'Désactiver']);
    choix[1].click();
    expect(TestBed.inject(FicheOuverte).demande()).toEqual({ type: 'membre', id: 'm1', edition: true });
  });

  it('ne propose que Voir et Réactiver pour un membre désactivé, et réactive après confirmation', async () => {
    const { ouvrirLeMenu, attendre } = await ouvrirAvecLaListe();
    const choix = ouvrirLeMenu(2);
    expect(choix.map((c) => c.textContent!.trim())).toEqual(['Voir la fiche', 'Réactiver']);

    const popup = monterConfirmation();
    choix[1].click();
    await popup.attendre();
    expect(popup.texte()).toContain('Êtes-vous sûr de vouloir réactiver Anne Fouda ?');
    await popup.annuler();
    serveur.expectNone('/api/personnel/m3/reactivation');

    ouvrirLeMenu(2)[1].click();
    await popup.attendre();
    await popup.valider();
    const requete = serveur.expectOne('/api/personnel/m3/reactivation');
    expect(requete.request.method).toBe('POST');
    requete.flush({ ...ANNE, actif: true });
    await attendre();
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PAGE);
    expect(TestBed.inject(Notifications).liste()[0].message).toBe('Anne Fouda est de nouveau actif.');
  });

  it('désactive après confirmation, puis recharge la liste', async () => {
    const { ouvrirLeMenu, attendre } = await ouvrirAvecLaListe();
    const popup = monterConfirmation();
    ouvrirLeMenu(0)[3].click();
    await popup.attendre();
    expect(popup.texte()).toContain('Êtes-vous sûr de vouloir désactiver Esther Ngo Bayiha ?');

    await popup.valider();
    serveur.expectOne('/api/personnel/m1/desactivation').flush({ ...ESTHER, actif: false });
    await attendre();
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PAGE);
    await attendre();
    expect(popup.ouvert()).toBe(false);
  });

  it('change le poste dans une boîte : le site disparaît pour un directeur', async () => {
    const { element, ouvrirLeMenu, attendre } = await ouvrirAvecLaListe();
    ouvrirLeMenu(0)[2].click();
    await attendre();
    const boite = element.querySelector<HTMLDialogElement>('dialog.boite-poste')!;
    expect(boite.hasAttribute('open')).toBe(true);
    expect(boite.querySelector<HTMLSelectElement>('#poste-site')!.value).toBe('s1');
    expect(boite.querySelectorAll('input[type="checkbox"]:checked').length).toBe(2);

    const role = boite.querySelector<HTMLSelectElement>('#poste-role')!;
    role.value = 'Directeur';
    role.dispatchEvent(new Event('change'));
    await attendre();
    expect(boite.querySelector('#poste-site')).toBeNull();
    expect(boite.querySelector('input[type="checkbox"]')).toBeNull();

    const popup = monterConfirmation();
    boite.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await popup.attendre();
    expect(popup.texte()).toContain('changer le poste de Esther Ngo Bayiha ?');
    expect(popup.texte()).toContain('Nouveau poste : directeur, tous les sites.');
    await popup.valider();
    const requete = serveur.expectOne('/api/personnel/m1/poste');
    expect(requete.request.method).toBe('PUT');
    expect(requete.request.body).toEqual({ role: 'Directeur', siteId: null, languesEnseignees: [] });
    requete.flush({ ...ESTHER, role: 'Directeur', siteId: null, languesEnseignees: [] });
    await attendre();
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PAGE);
    expect(boite.hasAttribute('open')).toBe(false);
    expect(TestBed.inject(Notifications).liste()[0].message).toBe('Esther Ngo Bayiha est maintenant directeur, tous les sites.');
  });

  it('ouvre la fiche en cliquant sur le nom, et se recharge quand la fiche a été modifiée', async () => {
    const { ligne, attendre } = await ouvrirAvecLaListe();
    const fiche = TestBed.inject(FicheOuverte);
    ligne(0).querySelector<HTMLButtonElement>('.personne__nom')!.click();
    expect(fiche.demande()).toEqual({ type: 'membre', id: 'm1', edition: false });

    fiche.signalerChangement();
    await attendre();
    const requete = serveur.expectOne((r) => r.url === '/api/personnel/liste');
    expect(requete.request.params.has('version')).toBe(false);
    requete.flush(PAGE);
  });
});
