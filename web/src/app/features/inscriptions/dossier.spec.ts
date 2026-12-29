import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Inscription } from '../../core/modeles';
import { Session } from '../../core/session';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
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
  ventes: [
    {
      id: 'v1', numeroRecu: 'REC-000040', documentId: 'd1', titre: 'Headway B1', quantite: 1, prixUnitaire: 12000, montant: 12000,
      mode: 'Especes', reference: null, dateVente: '2027-01-10', estAnnulee: false, motifAnnulation: null,
    },
  ],
  niveauSuivant: 'B2',
  pretePourNiveauSuivant: false,
};

registerLocaleData(localeFr);

/** Un bouton du dossier, par son texte. */
const bouton = (element: HTMLElement, texte: string): HTMLButtonElement =>
  Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.includes(texte))!;

describe('Dossier d’inscription', () => {
  beforeAll(imiterLesDialogues);

  let serveur: HttpTestingController;

  async function ouvrir(inscription: Inscription = INSCRIPTION) {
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
    serveur.expectOne('/api/inscriptions/i1').flush(inscription);
    await attendre();
    serveur.expectOne('/api/apprenants/a1').flush(
      { id: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', email: null, langueInterface: 'Francais', siteId: 's1' },
    );
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    return { fixture, element, attendre };
  }

  /** Le formulaire vient de s'ouvrir : il relit les moyens de paiement du centre. */
  const repondreMoyens = (modesPaiement = ['Especes', 'OrangeMoney', 'MtnMobileMoney', 'VirementBancaire']) =>
    serveur.expectOne('/api/centre').flush({ modesPaiement });

  /** Juste avant un envoi d'argent, le dossier est relu : on saura reconnaître l'envoi si la réponse se perd. */
  async function relireDossier(attendre: () => Promise<void>): Promise<void> {
    serveur.expectOne('/api/inscriptions/i1').flush(INSCRIPTION);
    await attendre();
  }

  afterEach(() => serveur.verify());

  it('résume chaque onglet à partir des vraies données', async () => {
    const { element } = await ouvrir();
    const onglets = Array.from(element.querySelectorAll('[role="tab"]')).map((o) => o.textContent ?? '');
    expect(onglets[0]).toContain('Reste 55\u202f000 FCFA');
    expect(onglets[1]).toContain('1 en retard depuis le 4 avril');
    expect(onglets[2]).toContain('Dernier : 30\u202f000 FCFA en Orange Money');
    expect(onglets[3]).toContain('Headway B1');
    expect(onglets[4]).toContain('6 77 12 34 56');
  });

  it('exige la référence pour un paiement Mobile Money, sans appeler l’API', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Encaisser').click();
    await attendre();
    repondreMoyens();
    await attendre();

    element.querySelectorAll<HTMLInputElement>('#formulaire-encaissement input[type="radio"]')[2].click();
    await attendre();
    element.querySelector<HTMLFormElement>('#formulaire-encaissement')!.dispatchEvent(new Event('submit'));
    await attendre();

    expect(element.textContent).toContain('Recopiez la référence du SMS');
    serveur.expectNone('/api/inscriptions/i1/paiements');
  });

  it('demande de confirmer une référence déjà utilisée pour une autre personne, puis l’envoie', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Encaisser').click();
    await attendre();
    repondreMoyens(['OrangeMoney']);
    await attendre();
    const formulaire = element.querySelector<HTMLFormElement>('#formulaire-encaissement')!;
    const saisir = (texte: string) => {
      const reference = element.querySelector<HTMLInputElement>('#reference')!;
      reference.value = texte;
      reference.dispatchEvent(new Event('input', { bubbles: true }));
    };
    saisir('OM-9');
    formulaire.dispatchEvent(new Event('submit'));
    await attendre();
    await relireDossier(attendre);
    serveur.expectOne('/api/inscriptions/i1/paiements').flush(
      { title: 'reference-partagee', status: 409, detail: 'Déjà sur le reçu REC-000040, pour une autre personne.' },
      { status: 409, statusText: 'Conflict' },
    );
    await attendre();
    expect(element.querySelector('.etat--attention')?.textContent).toContain('REC-000040');
    expect(bouton(element, 'Encaisser quand même')).toBeDefined();

    // Une autre référence ne garde pas la confirmation.
    saisir('OM-10');
    await attendre();
    expect(bouton(element, 'Encaisser quand même')).toBeUndefined();
    saisir('OM-9');
    formulaire.dispatchEvent(new Event('submit'));
    await attendre();
    await relireDossier(attendre);
    const sansConfirmation = serveur.expectOne('/api/inscriptions/i1/paiements');
    expect(sansConfirmation.request.body.referencePartagee).toBeUndefined();
    sansConfirmation.flush({ title: 'reference-partagee', status: 409, detail: 'REC-000040' }, { status: 409, statusText: 'Conflict' });
    await attendre();
    formulaire.dispatchEvent(new Event('submit'));
    await attendre();
    await relireDossier(attendre);
    const confirme = serveur.expectOne('/api/inscriptions/i1/paiements');
    expect(confirme.request.body.referencePartagee).toBe(true);
    confirme.flush({ paiementId: 'p2', numeroRecu: 'REC-000042', resteAPayer: 0, avance: 0 });
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush(INSCRIPTION);
  });

  it('montre l’avance venue du niveau précédent et celle partie au suivant', async () => {
    const { element } = await ouvrir({ ...INSCRIPTION, niveauFini: true, avanceRecue: 5000, avanceReportee: 7000 });
    expect(element.textContent).toContain('Niveau fini');
    expect(element.textContent).toContain('Dont avance reportée du niveau précédent');
    expect(element.textContent).toContain('Avance reportée sur le B2');
  });

  it('ne propose que les moyens activés par le centre, et envoie la référence du virement', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Encaisser').click();
    await attendre();
    repondreMoyens(['MtnMobileMoney', 'VirementBancaire']);
    await attendre();

    const options = element.querySelectorAll<HTMLInputElement>('#formulaire-encaissement input[type="radio"]');
    // Les espèces, choisies d'avance, ne sont plus acceptées : le premier moyen restant prend leur place.
    expect(Array.from(options).map((o) => o.checked)).toEqual([true, false]);
    options[1].click();
    await attendre();
    const envoyer = () => element.querySelector<HTMLFormElement>('#formulaire-encaissement')!.dispatchEvent(new Event('submit'));
    envoyer();
    await attendre();
    expect(element.textContent).toContain('Saisissez la référence du virement');

    const reference = element.querySelector<HTMLInputElement>('#reference')!;
    reference.value = ' VIR-2027-031 ';
    reference.dispatchEvent(new Event('input', { bubbles: true }));
    envoyer();
    await attendre();
    await relireDossier(attendre);
    const requete = serveur.expectOne('/api/inscriptions/i1/paiements');
    expect(requete.request.body).toEqual({ montant: 55000, mode: 'VirementBancaire', reference: 'VIR-2027-031' });
    requete.flush({ paiementId: 'p2', numeroRecu: 'REC-000042', resteAPayer: 0, avance: 0 });
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush(INSCRIPTION);
    await attendre();
  });

  it('encaisse, recharge le dossier et propose d’imprimer le reçu', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Encaisser').click();
    await attendre();
    repondreMoyens();
    await attendre();

    // Le montant proposé est le reste à payer.
    expect(element.querySelector<HTMLInputElement>('#montant')!.value).toBe('55000');
    element.querySelector<HTMLFormElement>('#formulaire-encaissement')!.dispatchEvent(new Event('submit'));
    await attendre();

    await relireDossier(attendre);
    const requete = serveur.expectOne('/api/inscriptions/i1/paiements');
    expect(requete.request.body).toEqual({ montant: 55000, mode: 'Especes', reference: null });
    requete.flush({ paiementId: 'p2', numeroRecu: 'REC-000042', resteAPayer: 0, avance: 0 });
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush({ ...INSCRIPTION, resteAPayer: 0 });
    await attendre();

    expect(element.textContent).toContain('reçu REC-000042');
    expect(element.querySelector('a[href="/inscriptions/i1/paiements/p2/recu"]')).not.toBeNull();
  });

  describe('quand la connexion se coupe pendant l’encaissement', () => {
    const PASSE = {
      id: 'p2', numeroRecu: 'REC-000042', montant: 55000, mode: 'Especes' as const, reference: null,
      datePaiement: '2027-02-01', estAnnule: false, motifAnnulation: null,
    };

    async function couperPendantLEnvoi() {
      const page = await ouvrir();
      bouton(page.element, 'Encaisser').click();
      await page.attendre();
      repondreMoyens();
      await page.attendre();
      page.element.querySelector<HTMLFormElement>('#formulaire-encaissement')!.dispatchEvent(new Event('submit'));
      await page.attendre();
      await relireDossier(page.attendre);
      serveur.expectOne('/api/inscriptions/i1/paiements').error(new ProgressEvent('error'));
      await page.attendre();
      return page;
    }

    it('retrouve le paiement déjà passé, sans l’envoyer une seconde fois', async () => {
      const { element, attendre } = await couperPendantLEnvoi();
      expect(element.textContent).toContain('N’encaissez pas à nouveau');

      serveur.expectOne('/api/inscriptions/i1').flush({ ...INSCRIPTION, resteAPayer: 0, paiements: [...INSCRIPTION.paiements, PASSE] });
      await attendre();
      serveur.expectOne('/api/inscriptions/i1').flush({ ...INSCRIPTION, resteAPayer: 0 });
      await attendre();

      expect(element.textContent).toContain('reçu REC-000042');
      serveur.expectNone('/api/inscriptions/i1/paiements');
    });

    it('dit que le paiement n’est pas passé et garde la saisie', async () => {
      const { element, attendre } = await couperPendantLEnvoi();
      serveur.expectOne('/api/inscriptions/i1').flush(INSCRIPTION);
      // La seconde lecture laisse au serveur le temps de finir.
      await vi.waitFor(() => serveur.expectOne('/api/inscriptions/i1').flush(INSCRIPTION), { timeout: 4_000 });
      await attendre();

      expect(element.textContent).toContain('Le paiement n’a pas été enregistré');
      expect(element.querySelector<HTMLInputElement>('#montant')!.value).toBe('55000');
    });
  });

  it('vend le manuel du cours, choisi d’avance, puis propose le reçu de la vente', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Vendre un document').click();
    await attendre();
    repondreMoyens();
    await attendre();
    serveur.expectOne('/api/documents').flush([
      { id: 'd0', titre: 'Dictionnaire', langueId: null, niveau: null, prix: 8000, actif: true, stocks: [{ siteId: 's1', quantite: 9 }] },
      { id: 'd1', titre: 'Headway B1', langueId: 'l1', niveau: 'B1', prix: 12000, actif: true, stocks: [{ siteId: 's1', quantite: 4 }] },
      { id: 'd2', titre: 'Headway B2', langueId: 'l1', niveau: 'B2', prix: 12000, actif: true, stocks: [] },
      { id: 'd3', titre: 'Menschen A1', langueId: 'l2', niveau: 'A1', prix: 15000, actif: true, stocks: [{ siteId: 's1', quantite: 5 }] },
    ]);
    await attendre();

    // Les documents d'une autre langue attendent qu'on les demande.
    expect(element.querySelectorAll('.document-a-vendre').length).toBe(3);
    bouton(element, 'Autres langues (1)').click();
    await attendre();
    expect(element.querySelectorAll('.document-a-vendre').length).toBe(4);

    const titres = Array.from(element.querySelectorAll('.document-a-vendre__titre')).map((t) => t.textContent);
    expect(titres).toEqual(['Headway B1', 'Headway B2', 'Dictionnaire', 'Menschen A1']);
    expect(Array.from(element.querySelectorAll<HTMLInputElement>('.document-a-vendre input')).map((r) => r.checked)).toEqual([true, false, false, false]);
    // Épuisé dans le site : on le voit, mais on ne peut pas le choisir.
    expect(element.querySelectorAll<HTMLInputElement>('.document-a-vendre input')[1].disabled).toBe(true);

    const quantite = element.querySelector<HTMLInputElement>('#quantite')!;
    quantite.value = '2';
    quantite.dispatchEvent(new Event('input', { bubbles: true }));
    await attendre();
    expect(element.querySelector('.vente__total')!.textContent).toContain('24 000');

    element.querySelector<HTMLFormElement>('form.vente')!.dispatchEvent(new Event('submit'));
    await attendre();
    await relireDossier(attendre);
    const requete = serveur.expectOne('/api/inscriptions/i1/ventes');
    expect(requete.request.body).toEqual({ documentId: 'd1', quantite: 2, mode: 'Especes', reference: null });
    requete.flush({ venteId: 'v2', numeroRecu: 'REC-000043', montant: 24000, stockRestant: 2 });
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush(INSCRIPTION);
    await attendre();

    expect(element.textContent).toContain('reçu REC-000043');
    expect(element.textContent).toContain('Il en reste 2 dans le site');
    expect(element.querySelector('a[href="/inscriptions/i1/ventes/v2/recu"]')).not.toBeNull();
  });

  it('refuse plus d’exemplaires qu’il n’en reste, sans appeler l’API', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Vendre un document').click();
    await attendre();
    repondreMoyens();
    await attendre();
    serveur.expectOne('/api/documents').flush([
      { id: 'd1', titre: 'Headway B1', langueId: 'l1', niveau: 'B1', prix: 12000, actif: true, stocks: [{ siteId: 's1', quantite: 4 }] },
    ]);
    await attendre();

    const quantite = element.querySelector<HTMLInputElement>('#quantite')!;
    quantite.value = '5';
    quantite.dispatchEvent(new Event('input', { bubbles: true }));
    element.querySelector<HTMLFormElement>('form.vente')!.dispatchEvent(new Event('submit'));
    await attendre();

    expect(element.textContent).toContain('Il n’en reste que 4 dans le site.');
    serveur.expectNone('/api/inscriptions/i1/ventes');
  });

  it('ouvre la vente dans un panneau et prévient avant d’abandonner une saisie', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Vendre un document').click();
    await attendre();
    repondreMoyens();
    await attendre();
    serveur.expectOne('/api/documents').flush([
      { id: 'd1', titre: 'Headway B1', langueId: 'l1', niveau: 'B1', prix: 12000, actif: true, stocks: [{ siteId: 's1', quantite: 4 }] },
    ]);
    await attendre();

    const vendre = element.querySelector<HTMLButtonElement>('.panneau__pied button[type="submit"]')!;
    expect(vendre.textContent).toContain('Vendre');
    expect(vendre.getAttribute('form')).toBe(element.querySelector('form.vente')!.id);

    // Le manuel choisi d'avance n'est pas une saisie ; la quantité tapée, si.
    const quantite = element.querySelector<HTMLInputElement>('#quantite')!;
    quantite.value = '2';
    quantite.dispatchEvent(new Event('input', { bubbles: true }));
    element.querySelector<HTMLButtonElement>('.panneau__fermer')!.click();
    await attendre();
    expect(element.querySelector('.alerte-saisie')!.hasAttribute('open')).toBe(true);

    element.querySelector<HTMLButtonElement>('.alerte-saisie__abandonner')!.click();
    await attendre();
    expect(element.querySelector('form.vente')).toBeNull();
  });

  it('ferme la vente sans question quand rien n’a été saisi', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Vendre un document').click();
    await attendre();
    repondreMoyens();
    await attendre();
    serveur.expectOne('/api/documents').flush([
      { id: 'd1', titre: 'Headway B1', langueId: 'l1', niveau: 'B1', prix: 12000, actif: true, stocks: [{ siteId: 's1', quantite: 4 }] },
    ]);
    await attendre();

    element.querySelector<HTMLButtonElement>('.panneau__fermer')!.click();
    await attendre();
    expect(element.querySelector('form.vente')).toBeNull();
  });

  it('annonce l’avance sous le montant dès qu’il dépasse ce qui reste dû', async () => {
    const { element, attendre } = await ouvrir();
    bouton(element, 'Encaisser').click();
    await attendre();
    repondreMoyens();
    await attendre();
    const aide = () => element.querySelector('#montant-message')!.textContent!.replace(/\s/g, ' ');
    expect(aide()).toBe('Reste à payer : 55 000 FCFA');

    const montant = element.querySelector<HTMLInputElement>('#montant')!;
    montant.value = '550000';
    montant.dispatchEvent(new Event('input', { bubbles: true }));
    await attendre();

    expect(aide()).toBe('495 000 FCFA seront une avance.');
  });

  it('annule un paiement avec un motif obligatoire, et la somme est de nouveau due', async () => {
    const { fixture, element, attendre } = await ouvrir();
    fixture.componentInstance['ongletActif'].set(2);
    await attendre();
    const popup = monterConfirmation();
    element.querySelector<HTMLButtonElement>('.paiements button')!.click();
    await popup.attendre();
    expect(popup.texte()).toContain('annuler le paiement REC-000041 ?');

    await popup.valider();
    expect(popup.texte()).toContain('Indiquez le motif');
    serveur.expectNone('/api/inscriptions/i1/paiements/p1/annulation');

    await popup.saisir('Transaction refusée');
    await popup.valider();
    const requete = serveur.expectOne('/api/inscriptions/i1/paiements/p1/annulation');
    expect(requete.request.body).toEqual({ motif: 'Transaction refusée' });
    requete.flush({
      ...INSCRIPTION, totalPaye: 0, resteAPayer: 85000,
      paiements: [{ ...INSCRIPTION.paiements[0], estAnnule: true, motifAnnulation: 'Transaction refusée' }],
    });
    await attendre();

    expect(element.querySelector('.paiements .tableau__annule')!.textContent).toContain('annulé : Transaction refusée');
    expect(element.querySelector('.paiements button')).toBeNull();
    expect(element.querySelector('[role="tab"]')!.textContent).toMatch(/Reste 85\s000 FCFA/);
  });

  it('encaisse encore sur une inscription terminée tant qu’il reste un montant dû, sans plus rien y vendre', async () => {
    const { element } = await ouvrir({ ...INSCRIPTION, statut: 'Terminee' });
    expect(bouton(element, 'Encaisser')).toBeDefined();
    expect(bouton(element, 'Vendre un document')).toBeUndefined();
  });

  it('n’encaisse plus sur une inscription terminée et soldée', async () => {
    const { element } = await ouvrir({ ...INSCRIPTION, statut: 'Terminee', resteAPayer: 0 });
    expect(bouton(element, 'Encaisser')).toBeUndefined();
  });

  it('montre le motif d’une inscription annulée, sans rien réclamer', async () => {
    const { element } = await ouvrir({
      ...INSCRIPTION, statut: 'Annulee', motifAnnulation: 'Inscrit deux fois', totalDu: 0, totalPaye: 0, resteAPayer: 0, echeances: [], paiements: [],
      livresCompris: [{ id: 'lc1', documentId: 'd1', titre: 'Headway B1', remisLe: null }],
    });
    expect(element.textContent).toContain('Inscription annulée : Inscrit deux fois');
    expect(bouton(element, 'Encaisser')).toBeUndefined();
    expect(bouton(element, 'Vendre un document')).toBeUndefined();
    expect(element.textContent).not.toContain('à remettre');
    expect(element.textContent).not.toContain('À solder avant le');
  });

  it('annule une vente avec un motif obligatoire', async () => {
    const { fixture, element, attendre } = await ouvrir();
    fixture.componentInstance['ongletActif'].set(3);
    await attendre();
    const popup = monterConfirmation();
    bouton(element, 'Annuler').click();
    await popup.attendre();

    await popup.valider();
    expect(popup.texte()).toContain('Indiquez le motif');
    serveur.expectNone('/api/inscriptions/i1/ventes/v1/annulation');

    await popup.saisir('Manuel rendu');
    await popup.valider();
    const requete = serveur.expectOne('/api/inscriptions/i1/ventes/v1/annulation');
    expect(requete.request.body).toEqual({ motif: 'Manuel rendu' });
    requete.flush({ ...INSCRIPTION, ventes: [{ ...INSCRIPTION.ventes[0], estAnnulee: true, motifAnnulation: 'Manuel rendu' }] });
    await attendre();

    expect(element.textContent).toContain('annulée : Manuel rendu');
    expect(popup.ouvert()).toBe(false);
  });

  it('n’annule la remise d’un livre qu’après confirmation', async () => {
    const { fixture, element, attendre } = await ouvrir();
    const livre = { id: 'x1', documentId: 'd1', titre: 'Headway B1', remisLe: '2027-03-22' };
    fixture.componentInstance['inscription'].set({ ...INSCRIPTION, ventes: [], livresCompris: [livre] });
    fixture.componentInstance['ongletActif'].set(3);
    await attendre();

    const popup = monterConfirmation();
    bouton(element, 'Annuler la remise').click();
    await popup.attendre();
    expect(popup.texte()).toContain('annuler la remise de « Headway B1 » ?');
    serveur.expectNone('/api/inscriptions/i1/livres/x1/remise');

    await popup.valider();
    const requete = serveur.expectOne('/api/inscriptions/i1/livres/x1/remise');
    expect(requete.request.method).toBe('DELETE');
    requete.flush({ ...INSCRIPTION, ventes: [], livresCompris: [{ ...livre, remisLe: null }] });
    await attendre();
    serveur.expectOne('/api/documents').flush([]);
    await attendre();
    expect(element.querySelector('shwo-livres-compris')!.textContent).toContain('À remettre');
  });

  it('garde un livre épuisé à remettre, sans bouton pour le donner', async () => {
    const { fixture, element, attendre } = await ouvrir();
    fixture.componentInstance['inscription'].set({
      ...INSCRIPTION, ventes: [], livresCompris: [{ id: 'x1', documentId: 'd1', titre: 'Headway B1', remisLe: null }],
    });
    fixture.componentInstance['ongletActif'].set(3);
    await attendre();
    serveur.expectOne('/api/documents').flush([
      { id: 'd1', titre: 'Headway B1', langueId: 'l1', niveau: 'B1', prix: 12000, actif: true, stocks: [{ siteId: 's1', quantite: 0 }] },
    ]);
    await attendre();

    expect(element.querySelectorAll('[role="tab"]')[3].textContent).toContain('1 livre à remettre');
    const livres = element.querySelector('shwo-livres-compris')!;
    expect(livres.textContent).toContain('Épuisé');
    expect(livres.querySelector('button')).toBeNull();
  });
});
