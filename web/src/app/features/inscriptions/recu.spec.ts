import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Recu } from '../../core/modeles';
import { Session } from '../../core/session';
import { monterConfirmation } from '../../shared/ui/confirmation-essais';
import { imiterLesDialogues } from '../../shared/ui/dialogue-essais';
import { RecuPaiement } from './recu';

registerLocaleData(localeFr);

const RECU: Recu = {
  numero: 'REC-000042',
  datePaiement: '2026-12-16',
  apprenant: 'Aïcha Mbarga',
  telephone: '+237677123456',
  site: 'Akwa',
  langue: 'Allemand',
  niveau: 'A1',
  montant: 25000,
  mode: 'Especes',
  reference: null,
  estAnnule: false,
  motifAnnulation: null,
  resteAPayer: 0,
  avance: 0,
  total: 37500,
  ventes: [{ numero: 'REC-000043', document: 'Menschen A1', quantite: 1, prixUnitaire: 12500, montant: 12500 }],
  centre: {
    id: 'c1',
    nom: 'BingDeutsch',
    adresse: 'Rue Joss, Akwa, Douala',
    telephone: null,
    email: 'contact@bingdeutsch.cm',
    mentionsRecu: 'Aucun remboursement après le début du niveau.',
    aLogo: false,
    logoModifieLe: null,
    modesPaiement: ['Especes'],
    numeroAgrement: '123/MINEFOP',
    numeroContribuable: null,
    styleRecu: 'Classique',
    messageRelance: '',
  },
};

describe('Reçu de paiement', () => {
  let serveur: HttpTestingController;

  afterEach(() => serveur.verify());

  it('porte le nom, les coordonnées et les mentions du centre qui l’émet', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(RecuPaiement);
    fixture.componentRef.setInput('id', 'i1');
    fixture.componentRef.setInput('paiementId', 'p1');
    fixture.detectChanges();
    await new Promise((r) => setTimeout(r));
    serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu').flush(RECU);
    await new Promise((r) => setTimeout(r));
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const element: HTMLElement = fixture.nativeElement;
    // L'image ne se charge pas : le texte du reçu s'affiche à sa place, rien ne bloque le guichet.
    serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu/image').flush(null, { status: 500, statusText: 'Erreur' });
    await new Promise((r) => setTimeout(r));
    fixture.detectChanges();
    expect(element.querySelector('shwo-feuille-recu .visuellement-cache')).toBeNull();
    // Le livre réglé avec le cours est sur la même feuille, et compte dans le total.
    expect(element.querySelector('.recu__lignes')!.textContent).toContain('Menschen A1');
    expect(element.querySelector('.recu__montant')!.textContent).toMatch(/37\s500/);
    expect(element.textContent).toContain('Agrément n° 123/MINEFOP');
    expect(element.querySelector('.recu__nom-centre')!.textContent).toContain('BingDeutsch');
    expect(element.querySelector('.recu__coordonnees')!.textContent).toContain('Site de Akwa');
    expect(element.querySelector('.recu__coordonnees')!.textContent).toContain('contact@bingdeutsch.cm');
    expect(element.querySelector('.recu__mentions')!.textContent).toContain('Aucun remboursement');
    // Sans logo importé, pas d'appel au logo : celui de Shwo s'affiche.
    expect(element.querySelector('.recu__logo')).toBeNull();
  });

  it('montre la feuille mise en page par le serveur et télécharge le PDF à son numéro', async () => {
    URL.createObjectURL = vi.fn(() => 'blob:recu');
    URL.revokeObjectURL = vi.fn();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(RecuPaiement);
    fixture.componentRef.setInput('id', 'i1');
    fixture.componentRef.setInput('paiementId', 'p1');
    const attendre = async () => {
      fixture.detectChanges();
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu').flush(RECU);
    await attendre();
    serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu/image').flush(new Blob(['png']));
    await attendre();

    const element: HTMLElement = fixture.nativeElement;
    expect(element.querySelector<HTMLImageElement>('.feuille-recu')!.getAttribute('src')).toBe('blob:recu');
    // Le texte reste là pour les lecteurs d'écran.
    expect(element.querySelector('.visuellement-cache .recu')!.textContent).toContain('Aïcha Mbarga');

    const clic = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
      expect(this.download).toBe('REC-000042.pdf');
    });
    Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.includes('Télécharger'))!.click();
    serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu/pdf').flush(new Blob(['%PDF']));
    await attendre();
    expect(clic).toHaveBeenCalledOnce();
    clic.mockRestore();
  });

  it('annule le paiement avec son motif, puis recharge le reçu barré', async () => {
    imiterLesDialogues();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    vi.spyOn(TestBed.inject(Session), 'aLeRole').mockReturnValue(true);
    const fixture = TestBed.createComponent(RecuPaiement);
    fixture.componentRef.setInput('id', 'i1');
    fixture.componentRef.setInput('paiementId', 'p1');
    const attendre = async () => {
      fixture.detectChanges();
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    const image = () => serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu/image').flush(null, { status: 500, statusText: 'Erreur' });
    await attendre();
    serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu').flush(RECU);
    await attendre();
    image();
    await attendre();

    const element: HTMLElement = fixture.nativeElement;
    const annuler = () => Array.from(element.querySelectorAll('button')).find((b) => b.textContent!.includes('Annuler le paiement'));
    const popup = monterConfirmation();
    annuler()!.click();
    await popup.attendre();
    await popup.saisir('Erreur de saisie');
    await popup.valider();
    const requete = serveur.expectOne('/api/inscriptions/i1/paiements/p1/annulation');
    expect(requete.request.body).toEqual({ motif: 'Erreur de saisie' });
    requete.flush({});
    await attendre();
    serveur.expectOne('/api/inscriptions/i1/paiements/p1/recu').flush({ ...RECU, estAnnule: true, motifAnnulation: 'Erreur de saisie' });
    await attendre();
    // La feuille se recharge avec la mention.
    image();
    await attendre();

    expect(element.textContent).toContain('Paiement annulé : Erreur de saisie');
    expect(annuler()).toBeUndefined();
  });
});
