import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Inscription } from '../../core/modeles';
import { Session } from '../../core/session';
import { DossierInscription } from './dossier';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';

const INSCRIPTION: Inscription = {
  id: 'i1',
  apprenantId: 'a1',
  siteId: 's1',
  langueId: 'l1',
  niveau: 'B1',
  statut: 'Active',
  dateDebut: '2027-01-10',
  dateFin: null,
  prix: 75000,
  fraisInscription: 10000,
  dateFinNiveau: '2027-04-04',
  totalDu: 85000,
  totalPaye: 30000,
  resteAPayer: 55000,
  avance: 0,
  echeances: [
    { type: 'FraisInscription', numero: 0, dateEcheance: '2027-01-10', montantDu: 10000, montantPaye: 10000, resteAPayer: 0, estSoldee: true, enRetard: false },
    { type: 'PrixNiveau', numero: 0, dateEcheance: '2027-04-04', montantDu: 75000, montantPaye: 20000, resteAPayer: 55000, estSoldee: false, enRetard: true },
  ],
  paiements: [
    { id: 'p1', numeroRecu: 'REC-000041', montant: 30000, mode: 'OrangeMoney', reference: 'OM-1', datePaiement: '2027-01-10', estAnnule: false, motifAnnulation: null },
  ],
  niveauSuivant: 'B2',
  pretePourNiveauSuivant: false,
};

registerLocaleData(localeFr);

describe('Dossier d’inscription', () => {
  beforeAll(imiterLesDialogues);

  let serveur: HttpTestingController;

  async function ouvrir() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }] });
    serveur = TestBed.inject(HttpTestingController);
    vi.spyOn(TestBed.inject(Session), 'aLeRole').mockReturnValue(true);

    const fixture = TestBed.createComponent(DossierInscription);
    fixture.componentRef.setInput('id', 'i1');
    // whenStable() attendrait aussi les requêtes encore ouvertes : on avance donc à la main.
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.match((r) => ['/api/sites', '/api/langues', '/api/tarifs'].includes(r.url)).forEach((r) => r.flush([]));
    serveur.expectOne('/api/inscriptions/i1').flush(INSCRIPTION);
    await attendre();
    serveur.expectOne('/api/apprenants/a1').flush(
      { id: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', email: null, langueInterface: 'Francais', siteId: 's1' },
    );
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    return { fixture, element, attendre };
  }

  afterEach(() => serveur.verify());

  it('résume chaque onglet à partir des vraies données', async () => {
    const { element } = await ouvrir();
    const onglets = Array.from(element.querySelectorAll('[role="tab"]')).map((o) => o.textContent ?? '');
    expect(onglets[0]).toContain('Reste 55\u202f000 FCFA');
    expect(onglets[1]).toContain('1 en retard depuis le 4 avril');
    expect(onglets[2]).toContain('Dernier : 30\u202f000 FCFA en Orange Money');
    expect(onglets[3]).toContain('6 77 12 34 56');
  });

  it('exige la référence pour un paiement Mobile Money, sans appeler l’API', async () => {
    const { element, attendre } = await ouvrir();
    element.querySelector<HTMLButtonElement>('.dossier__actions button')!.click();
    await attendre();

    element.querySelectorAll<HTMLInputElement>('#formulaire-encaissement input[type="radio"]')[2].click();
    await attendre();
    element.querySelector<HTMLFormElement>('#formulaire-encaissement')!.dispatchEvent(new Event('submit'));
    await attendre();

    expect(element.textContent).toContain('Recopiez la référence du SMS');
    serveur.expectNone('/api/inscriptions/i1/paiements');
  });

  it('encaisse, recharge le dossier et propose d’imprimer le reçu', async () => {
    const { element, attendre } = await ouvrir();
    element.querySelector<HTMLButtonElement>('.dossier__actions button')!.click();
    await attendre();

    // Le montant proposé est le reste à payer.
    expect(element.querySelector<HTMLInputElement>('#montant')!.value).toBe('55000');
    element.querySelector<HTMLFormElement>('#formulaire-encaissement')!.dispatchEvent(new Event('submit'));
    await attendre();

    const requete = serveur.expectOne('/api/inscriptions/i1/paiements');
    expect(requete.request.body).toEqual({ montant: 55000, mode: 'Especes', reference: null });
    requete.flush({ paiementId: 'p2', numeroRecu: 'REC-000042', resteAPayer: 0, avance: 0 });
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush({ ...INSCRIPTION, resteAPayer: 0 });
    await attendre();

    expect(element.textContent).toContain('reçu REC-000042');
    expect(element.querySelector('a[href="/inscriptions/i1/paiements/p2/recu"]')).not.toBeNull();
  });
});
