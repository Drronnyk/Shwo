import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { provideRouter } from '@angular/router';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { MembrePersonnel } from '../../core/modeles';
import { FicheMembre } from './fiche-membre';

registerLocaleData(localeFr);

const ESTHER: MembrePersonnel = {
  id: 'm1', nom: 'Ngo Bayiha', prenom: 'Esther', telephone: '+237677123456', email: null,
  role: 'Enseignant', siteId: 's1', languesEnseignees: ['l1'], arriveLe: '2027-05-20T09:30:00Z', actif: true,
  niveauxEnseignes: [{ langueId: 'l1', niveaux: ['B1', 'B2'] }],
  dossier: {
    piece: { type: 'Cni', numero: '123456789', expireLe: '2020-01-31' },
    etatCivil: { dateNaissance: null, lieuNaissance: null, sexe: 'Feminin', nationalite: 'CM', ville: 'Douala', quartier: 'Makepe' },
    niveauEtudes: 'Licence',
    contrat: { type: 'Vacataire', debut: '2027-01-04', fin: null },
    anneesExperience: 5, certifications: 'DELF B2', joursDisponibles: ['Monday', 'Saturday'],
    paie: { mode: 'Horaire', remuneration: 3000, numeroCnps: null, mobileMoney: '+237677123456', compteBancaire: null },
    urgence: { nom: 'Paul Ngo', lien: 'frère', telephone: '+237699001122' },
  },
};

describe('Fiche d’un membre du personnel', () => {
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

  async function ouvrir(edition = false) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'd@shwo.cm', role: 'Directeur', siteId: null },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(FicheMembre);
    fixture.componentRef.setInput('id', 'm1');
    fixture.componentRef.setInput('edition', edition);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([{ id: 'l1', nom: 'Anglais', code: 'en' }]);
    serveur.expectOne('/api/tarifs').flush([]);
    serveur.expectOne('/api/personnel/m1').flush(ESTHER);
    await attendre();
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const onglet = (n: number) => element.querySelectorAll<HTMLButtonElement>('.panneau__onglet')[n];
    return { fixture, element, attendre, onglet };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('présente le membre dans le panneau : nom, poste, et ses informations', async () => {
    const { element } = await ouvrir();
    expect(element.querySelector('.panneau__titre')!.textContent!.trim()).toBe('Esther Ngo Bayiha');
    expect(element.querySelector('.panneau__sous-titre')!.textContent).toBe('Enseignant, site Akwa');
    expect(element.querySelector('.panneau__contenu')!.textContent).toContain('20 mai 2027');
    const contenu = element.querySelector('.panneau__contenu')!.textContent!;
    expect(contenu).toContain('CNI n° 123456789');
    expect(contenu).toContain('Expirée le 31 janvier 2020');
    expect(contenu).toContain('Makepe, Douala');
    expect(contenu).toContain('Paul Ngo (frère)');
  });

  it('montre le poste et les langues dans l’onglet Poste', async () => {
    const { element, attendre, onglet } = await ouvrir();
    onglet(1).click();
    await attendre();
    const contenu = element.querySelector('.panneau__contenu')!.textContent!;
    expect(contenu).toContain('Akwa');
    expect(contenu).toContain('Anglais (B1, B2)');
    expect(contenu).toContain('Vacataire');
    expect(contenu).toContain('lundi, samedi');
    expect(contenu).toContain('5 ans');
    // L'action de l'en-tête suit l'onglet.
    expect(element.querySelector('.panneau__actions')!.textContent).toContain('Changer le rôle ou le site');
  });

  it('montre la paie dans son onglet, et y ouvre le formulaire de la fiche', async () => {
    const { element, attendre, onglet } = await ouvrir();
    expect(element.querySelector('.panneau__contenu')!.textContent).not.toContain('3 000');
    onglet(2).click();
    await attendre();
    const contenu = element.querySelector('.panneau__contenu')!.textContent!;
    expect(contenu).toContain('Taux horaire');
    expect(contenu).toContain('6 77 12 34 56');

    element.querySelector<HTMLButtonElement>('.panneau__actions button')!.click();
    await attendre();
    serveur.expectOne('/api/personnel/m1').flush(ESTHER);
    await attendre();
    expect(element.querySelector('shwo-formulaire-membre form')).not.toBeNull();
  });

  it('modifie sur place : le formulaire s’ouvre dans le panneau, ses boutons en bas à droite', async () => {
    const { element, attendre } = await ouvrir(true);
    serveur.expectOne('/api/personnel/m1').flush(ESTHER);
    await attendre();
    await attendre();

    expect(element.querySelector('shwo-formulaire-membre form')).not.toBeNull();
    expect(element.querySelector('.panneau__pied button[type="submit"]')!.textContent).toContain('Enregistrer');

    // Annuler referme le formulaire et revient aux informations.
    element.querySelector<HTMLButtonElement>('.panneau__pied button[type="button"]')!.click();
    await attendre();
    expect(element.querySelector('shwo-formulaire-membre')).toBeNull();
  });

  it('se ferme par la croix', async () => {
    const { element } = await ouvrir();
    const fiche = TestBed.inject(FicheOuverte);
    fiche.ouvrir('membre', 'm1');
    element.querySelector<HTMLButtonElement>('.panneau__fermer')!.click();
    expect(fiche.demande()).toBeNull();
  });
});
