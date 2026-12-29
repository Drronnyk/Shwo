import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';
import { RecuVente } from './recu-vente';

registerLocaleData(localeFr);

const RECU = {
  numero: 'REC-000009', dateVente: '2026-12-29', apprenant: 'Rose Eto', telephone: '+237699887766', site: 'Akwa', document: 'Menschen A1',
  quantite: 1, prixUnitaire: 15000, montant: 15000, mode: 'Especes', reference: null, estAnnulee: false, motifAnnulation: null, centre: null, paiementId: null,
};

describe('Reçu d’une vente sans inscription', () => {
  beforeAll(imiterLesDialogues);

  it('s’annule d’ici avec un motif, et la feuille se recharge', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    const serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(RecuVente);
    fixture.componentRef.setInput('venteId', 'v1');
    const attendre = async () => {
      fixture.detectChanges();
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    const element: HTMLElement = fixture.nativeElement;
    const annuler = () => Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.includes('Annuler la vente'));
    await attendre();
    serveur.expectOne('/api/ventes/v1/recu').flush(RECU);
    await attendre();
    serveur.expectOne('/api/ventes/v1/recu/image').flush(null, { status: 500, statusText: 'Erreur' });
    await attendre();
    expect(element.querySelector('.page__retour')!.getAttribute('href')).toBe('/documents');

    const popup = monterConfirmation();
    annuler()!.click();
    await popup.attendre();
    await popup.saisir('Livre rendu');
    await popup.valider();
    const requete = serveur.expectOne('/api/ventes/v1/annulation');
    expect(requete.request.body).toEqual({ motif: 'Livre rendu' });
    requete.flush({ ...RECU, estAnnulee: true, motifAnnulation: 'Livre rendu' });
    await attendre();

    serveur.expectOne('/api/ventes/v1/recu/image').flush(null, { status: 500, statusText: 'Erreur' });
    expect(element.textContent).toContain('Vente annulée : Livre rendu');
    expect(annuler()).toBeUndefined();
    serveur.verify();
  });
});
