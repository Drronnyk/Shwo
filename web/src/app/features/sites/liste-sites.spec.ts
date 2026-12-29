import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { ListeSites } from './liste-sites';

const AKWA = {
  id: 's1', nom: 'Akwa', ville: 'Douala', adresse: 'Rue Joss', telephone: '+237233420000', responsableId: null, actif: true,
  horaires: [
    { jour: 'Monday', ouverture: '08:00:00', fermeture: '18:00:00' },
    { jour: 'Tuesday', ouverture: '08:00:00', fermeture: '18:00:00' },
  ],
};
const BASTOS = { id: 's2', nom: 'Bastos', ville: 'Yaoundé', adresse: null, telephone: null, responsableId: null, actif: false, horaires: [] };
const ANGLAIS = {
  id: 'l1', nom: 'Anglais', code: 'en', drapeau: 'gb', couleur: '#1f6feb', description: null, fraisInscription: 10000,
  niveaux: [{ niveau: 'A1', dureeSemaines: 12 }], sitesActifs: ['s1'],
};

describe('Onglet Sites', () => {
  let serveur: HttpTestingController;

  beforeAll(() => {
    HTMLDialogElement.prototype.showModal = function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    };
    HTMLDialogElement.prototype.close = function (this: HTMLDialogElement) {
      this.removeAttribute('open');
      this.dispatchEvent(new Event('close'));
    };
  });

  async function ouvrir(vue?: string, nouveau?: string) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role: 'Directeur', siteId: null },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ListeSites);
    fixture.componentRef.setInput('vue', vue);
    fixture.componentRef.setInput('nouveau', nouveau);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([AKWA, BASTOS]);
    serveur.expectOne('/api/langues').flush([ANGLAIS]);
    serveur.expectOne('/api/tarifs').flush([{ id: 't1', langueId: 'l1', siteId: 's1', niveau: 'A1', prix: 75000 }]);
    serveur.expectOne('/api/sites/apercu').flush([
      { siteId: 's1', apprenantsActifs: 42, inscriptionsEnCours: 45, secretaires: 2, enseignants: 5, responsable: 'Esther Ngo' },
      { siteId: 's2', apprenantsActifs: 0, inscriptionsEnCours: 0, secretaires: 0, enseignants: 0, responsable: null },
    ]);
    await attendre();
    const element = fixture.nativeElement as HTMLElement;
    const texte = (el: Element = element) => el.textContent!.replace(/\s+/g, ' ');
    const bouton = (libelle: string) =>
      Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent!.includes(libelle))!;
    return { element, attendre, texte, bouton };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('ouvre tout de suite le formulaire quand on arrive de l’accueil pour créer un site', async () => {
    const { element } = await ouvrir(undefined, '1');
    serveur.expectOne('villes/CM.json').flush([]);
    expect(element.querySelector('shwo-formulaire-site')).not.toBeNull();
  });

  it('montre chaque site avec son état, ses horaires, ses effectifs, son personnel et ses langues', async () => {
    const { element, texte } = await ouvrir();

    const [akwa, bastos] = Array.from(element.querySelectorAll('.carte'));
    expect(texte(akwa)).toContain('Ouvert');
    expect(texte(akwa)).toContain('lun.–mar. 8 h – 18 h');
    expect(texte(akwa)).toContain('42 apprenants actifs');
    expect(texte(akwa)).toContain('2 secrétaires · 5 enseignants · responsable : Esther Ngo');
    expect(akwa.querySelector('img[alt="Anglais"]')).not.toBeNull();
    expect(texte(bastos)).toContain('Fermé');
    expect(texte(bastos)).toContain('Horaires non renseignés');
    expect(texte()).toContain('2 sites, dont 1 ouvert');
  });

  it('dit dans la fiche aussi que les horaires manquent, au lieu de « Fermé » sept fois', async () => {
    const { element, attendre } = await ouvrir();
    element.querySelectorAll<HTMLElement>('button.carte')[1].click();
    await attendre();
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PERSONNEL_VIDE);
    await attendre();

    const horaires = element.querySelector('[aria-labelledby="titre-horaires"]')!;
    expect(horaires.textContent).toContain('Non renseignés');
    expect(horaires.textContent).not.toContain('Fermé');
  });

  it('passe des cartes au tableau par l’adresse, qui garde la vue choisie', async () => {
    const { element, bouton } = await ouvrir();
    const naviguer = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    expect(element.querySelector('table')).toBeNull();
    expect(bouton('Cartes').getAttribute('aria-pressed')).toBe('true');
    bouton('Tableau').click();
    expect(naviguer).toHaveBeenCalledWith([], { queryParams: { vue: 'tableau' }, queryParamsHandling: 'merge' });
  });

  it('montre les mêmes sites en tableau, avec « Modifier » dans le menu de la ligne', async () => {
    const { element, texte, attendre, bouton } = await ouvrir('tableau');

    expect(element.querySelector('.carte')).toBeNull();
    const [akwa, bastos] = Array.from(element.querySelectorAll('.liste__tableau tbody tr')).map((l) => texte(l));
    expect(akwa).toContain('lun.–mar. 8 h – 18 h');
    expect(akwa).toContain('42 actifs');
    expect(akwa).toContain('7 membres');
    expect(akwa).toContain('Esther Ngo');
    expect(bastos).toContain('Fermé');
    expect(bastos).toContain('Sans responsable');

    element.querySelector<HTMLElement>('button[aria-label="Actions pour Akwa"]')!.click();
    await attendre();
    bouton('Modifier').click();
    await attendre();
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PERSONNEL_VIDE);
    await attendre();
    expect(element.querySelector<HTMLInputElement>('#site-nom')!.value).toBe('Akwa');
  });

  it('crée un site avec ses horaires cochés, et refuse une fermeture avant l’ouverture', async () => {
    const { element, attendre, bouton } = await ouvrir();

    bouton('Nouveau site').click();
    await attendre();
    const saisir = (selecteur: string, valeur: string) => {
      const champ = element.querySelector<HTMLInputElement>(selecteur)!;
      champ.value = valeur;
      champ.dispatchEvent(new Event('input'));
    };
    saisir('#site-nom', 'Bonapriso');
    serveur.expectOne('villes/CM.json').flush([['Douala', 4.048, 9.704], ['Yaoundé', 3.867, 11.517]]);
    element.querySelector<HTMLButtonElement>('#site-ville')!.click();
    await attendre();
    saisir('.choix-recherche__recherche', 'doua');
    await attendre();
    element.querySelector<HTMLElement>('.choix-recherche__option')!.click();
    const lundi = element.querySelectorAll<HTMLInputElement>('.jour input[type="checkbox"]')[0];
    lundi.click();
    await attendre();
    const heures = element.querySelectorAll<HTMLInputElement>('.jour input[type="time"]');
    heures[0].value = '18:00';
    heures[0].dispatchEvent(new Event('input'));
    heures[1].value = '08:00';
    heures[1].dispatchEvent(new Event('input'));
    await attendre();

    element.querySelector<HTMLFormElement>('#formulaire-site')!.dispatchEvent(new Event('submit'));
    await attendre();
    expect(element.textContent).toContain('La fermeture doit suivre l’ouverture.');
    serveur.expectNone('/api/sites');

    heures[0].value = '08:00';
    heures[0].dispatchEvent(new Event('input'));
    heures[1].value = '18:00';
    heures[1].dispatchEvent(new Event('input'));
    element.querySelector<HTMLFormElement>('#formulaire-site')!.dispatchEvent(new Event('submit'));
    await attendre();

    const creation = serveur.expectOne((r) => r.method === 'POST' && r.url === '/api/sites');
    expect(creation.request.body).toEqual({
      nom: 'Bonapriso', pays: 'CM', ville: 'Douala', adresse: null, telephone: null, responsableId: null,
      horaires: [{ jour: 'Monday', ouverture: '08:00:00', fermeture: '18:00:00' }],
    });
    creation.flush('s3');
    await attendre();
    // Le référentiel est relu, puis l'aperçu.
    serveur.expectOne('/api/sites').flush([AKWA, BASTOS]);
    serveur.expectOne('/api/langues').flush([ANGLAIS]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    serveur.expectOne('/api/sites/apercu').flush([]);
  });

  const PERSONNEL_VIDE = {
    membres: [], page: 1, taille: 50, totalFiltre: 0, nombreDePages: 0,
    indicateurs: { total: 0, secretaires: 0, enseignants: 0, directeurs: 0, actifs: 0, desactives: 0 },
  };

  it('ferme un site seulement après confirmation', async () => {
    const { element, attendre, bouton, texte } = await ouvrir();

    (element.querySelector('.carte') as HTMLButtonElement).click();
    await attendre();
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PERSONNEL_VIDE);
    await attendre();
    expect(texte()).toContain('Rue Joss');

    const popup = monterConfirmation();
    bouton('Fermer le site').click();
    await popup.attendre();
    expect(popup.texte()).toContain('Êtes-vous sûr de vouloir fermer le site Akwa ?');
    serveur.expectNone('/api/sites/s1/fermeture');

    await popup.valider();
    serveur.expectOne('/api/sites/s1/fermeture').flush({ ...AKWA, actif: false });
    await attendre();
    serveur.expectOne('/api/sites').flush([{ ...AKWA, actif: false }, BASTOS]);
    serveur.expectOne('/api/langues').flush([ANGLAIS]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    serveur.expectOne('/api/sites/apercu').flush([]);
    await attendre();
  });

  it('ouvre la localisation du site, sans « Modifier » qui ferait perdre un point pas encore enregistré', async () => {
    const { element, attendre, bouton } = await ouvrir();

    (element.querySelector('.carte') as HTMLButtonElement).click();
    await attendre();
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PERSONNEL_VIDE);
    await attendre();
    expect(bouton('Modifier')).toBeDefined();

    bouton('Localisation').click();
    await attendre();
    serveur.expectOne('villes/CM.json').flush([['Douala', 4.048, 9.704]]);
    await attendre();
    await attendre();
    serveur.expectOne('/api/sites/carte/configuration').flush({ cleGoogle: null });
    expect(element.querySelector('shwo-carte-position')).not.toBeNull();
    expect(bouton('Modifier')).toBeUndefined();
  });

  it('ferme une langue sur le site avec son interrupteur', async () => {
    const { element, attendre, bouton } = await ouvrir();

    (element.querySelector('.carte') as HTMLButtonElement).click();
    await attendre();
    serveur.expectOne((r) => r.url === '/api/personnel/liste').flush(PERSONNEL_VIDE);
    await attendre();
    bouton('Langues').click();
    await attendre();

    const interrupteur = element.querySelector<HTMLInputElement>('.interrupteur input')!;
    expect(interrupteur.checked).toBe(true);
    const popup = monterConfirmation();
    interrupteur.click();
    await popup.attendre();
    // Annuler remet l'interrupteur à sa place.
    await popup.annuler();
    expect(interrupteur.checked).toBe(true);
    serveur.expectNone('/api/langues/l1/sites/s1');

    interrupteur.click();
    await popup.attendre();
    await popup.valider();

    const fermeture = serveur.expectOne('/api/langues/l1/sites/s1');
    expect(fermeture.request.method).toBe('DELETE');
    fermeture.flush({ ...ANGLAIS, sitesActifs: [] });
    await attendre();
    serveur.expectOne('/api/sites').flush([AKWA, BASTOS]);
    serveur.expectOne('/api/langues').flush([{ ...ANGLAIS, sitesActifs: [] }]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    serveur.expectOne('/api/sites/apercu').flush([]);
  });
});
