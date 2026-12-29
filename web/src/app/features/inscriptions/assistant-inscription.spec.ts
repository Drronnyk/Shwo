import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';
import { AssistantInscription } from './assistant-inscription';

describe('Nouvelle inscription : la vente du manuel', () => {
  beforeAll(imiterLesDialogues);

  let serveur: HttpTestingController;

  /** L'assistant, juste après l'enregistrement de l'inscription i1. */
  async function inscrire() {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(AssistantInscription);
    fixture.componentRef.setInput('siteId', 's1');
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    fixture.componentInstance['inscrite']('i1');
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush({ id: 'i1', siteId: 's1', langueId: 'l1', niveau: 'B1', resteAPayer: 85000 });
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const actions = () =>
      Array.from(element.querySelectorAll('.panneau__pied :is(button, a)')).map((b) => b.textContent!.trim());
    return { fixture, element, attendre, actions };
  }

  it('propose le manuel une fois le paiement encaissé', async () => {
    const { fixture, element, attendre, actions } = await inscrire();
    expect(actions()).toEqual(['Plus tard', 'Encaisser']);

    fixture.componentInstance['paiementEnregistre']({ paiementId: 'p1', numeroRecu: 'REC-000001', resteAPayer: 0, avance: 0 });
    await attendre();
    expect(actions()).toEqual(['Nouvelle inscription', 'Imprimer le reçu']);

    Array.from(element.querySelectorAll('button')).find((b) => b.textContent?.includes('Vendre un manuel'))!.click();
    await attendre();
    expect(element.querySelector('form.vente')).not.toBeNull();

    // Réglé avec le cours : même moyen, même référence, et la vente rejoint la facture du paiement.
    serveur.expectOne('/api/inscriptions/i1').flush({
      id: 'i1', siteId: 's1', langueId: 'l1', niveau: 'B1', resteAPayer: 0, ventes: [],
      paiements: [{ id: 'p1', numeroRecu: 'REC-000001', montant: 85000, mode: 'OrangeMoney', reference: 'OM-1', estAnnule: false }],
    });
    serveur.expectOne('/api/documents').flush([
      { id: 'd1', titre: 'Headway B1', langueId: 'l1', niveau: 'B1', prix: 12000, actif: true, stocks: [{ siteId: 's1', quantite: 4 }] },
    ]);
    await attendre();
    await attendre();
    element.querySelector<HTMLFormElement>('form.vente')!.dispatchEvent(new Event('submit'));
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush({ paiements: [], ventes: [] });
    await attendre();
    expect(serveur.expectOne('/api/inscriptions/i1/ventes').request.body).toEqual({
      documentId: 'd1', quantite: 1, mode: 'OrangeMoney', reference: 'OM-1', paiementId: 'p1',
    });
  });

  it('donne le reçu de la vente, même sans paiement du cours', async () => {
    const { fixture, element, attendre, actions } = await inscrire();
    fixture.componentInstance['onglet'].set('manuels');
    await attendre();
    serveur.expectOne('/api/documents').flush([
      { id: 'd1', titre: 'Headway B1', langueId: 'l1', niveau: 'B1', prix: 12000, actif: true, stocks: [{ siteId: 's1', quantite: 4 }] },
    ]);
    await attendre();
    expect(actions()).toEqual(['Pas de manuel', 'Vendre']);

    element.querySelector<HTMLFormElement>('form.vente')!.dispatchEvent(new Event('submit'));
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush({ paiements: [], ventes: [] });
    await attendre();
    serveur.expectOne('/api/inscriptions/i1/ventes').flush({ venteId: 'v1', numeroRecu: 'REC-000002', montant: 12000, stockRestant: 3 });
    await attendre();
    expect(actions()).toEqual(['Nouvelle inscription', 'Imprimer le reçu']);
    expect(element.querySelector('a[href="/inscriptions/i1/ventes/v1/recu"]')).not.toBeNull();
  });

  it('remet le livre compris dans les frais sans rien vendre, même si le paiement attend', async () => {
    const { fixture, element, attendre, actions } = await inscrire();
    const livre = { id: 'x1', documentId: 'd1', titre: 'Headway B1', remisLe: null as string | null };
    const dossier = { id: 'i1', siteId: 's1', langueId: 'l1', niveau: 'B1', resteAPayer: 85000, paiements: [], ventes: [], livresCompris: [livre] };
    fixture.componentInstance['inscription'].reload();
    await attendre();
    serveur.expectOne('/api/inscriptions/i1').flush(dossier);
    await attendre();
    const bouton = (texte: string) => Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.trim() === texte);

    bouton('Plus tard')!.click();
    await attendre();
    serveur.expectOne('/api/documents').flush([
      { id: 'd1', titre: 'Headway B1', langueId: 'l1', niveau: 'B1', prix: 12000, actif: true, stocks: [{ siteId: 's1', quantite: 4 }] },
    ]);
    await attendre();
    expect(element.querySelector('form.vente')).toBeNull();
    expect(element.textContent).toContain('4 exemplaires');

    bouton('Remettre')!.click();
    await attendre();
    const envoi = serveur.expectOne('/api/inscriptions/i1/livres/x1/remise');
    expect(envoi.request.method).toBe('POST');
    envoi.flush({ ...dossier, livresCompris: [{ ...livre, remisLe: '2027-01-10' }] });
    await attendre();
    expect(bouton('Remettre')).toBeUndefined();
    expect(bouton('Annuler la remise')).toBeDefined();
    expect(actions()).toEqual(['Nouvelle inscription', 'Voir le dossier']);
  });

  it('fait compléter la fiche d’un client avant de choisir son cours', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(AssistantInscription);
    fixture.componentRef.setInput('siteId', 's1');
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    const vide = { piece: null, etatCivil: null, niveauEtudes: null, profession: null, objectif: null, responsable: null };
    const rose = { id: 'c1', nom: 'Eto', prenom: 'Rose', telephone: '+237699887766', email: null, siteId: 's1' };
    const fiche = { ...rose, langueInterface: 'Francais', estClient: true, profil: vide };
    const element: HTMLElement = fixture.nativeElement;
    await attendre();
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush({
      apprenants: [{ ...rose, formations: [], situation: 'Client', resteAPayer: 0 }], page: 1, taille: 15, totalFiltre: 1, nombreDePages: 1,
      indicateurs: { total: 0, inscrits: 0, enRetard: 0, sansInscription: 0 },
    });
    await attendre();
    const carte = element.querySelector<HTMLButtonElement>('[role="radio"]')!;
    expect(carte.textContent).toContain('Client');

    carte.click();
    await attendre();
    serveur.expectOne('/api/apprenants/c1').flush(fiche);
    fixture.componentInstance['passerAuCours']();
    await attendre();
    serveur.match('/api/apprenants/c1').forEach((r) => r.flush(fiche));
    await attendre();
    expect(element.querySelector('#piece-type')).not.toBeNull();
    expect(element.querySelector('shwo-formulaire-inscription')).toBeNull();

    fixture.componentInstance['client'].reload();
    await attendre();
    serveur.expectOne('/api/apprenants/c1').flush({
      ...fiche, profil: { ...vide, piece: { type: 'Cni', numero: '1', expireLe: null }, etatCivil: { dateNaissance: '1998-04-12' } },
    });
    await attendre();
    expect(element.querySelector('shwo-formulaire-inscription')).not.toBeNull();
  });
});
