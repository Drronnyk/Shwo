import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Recu } from '../../core/modeles';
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
    expect(element.textContent).toContain('Agrément n° 123/MINEFOP');
    expect(element.querySelector('.recu__nom-centre')!.textContent).toContain('BingDeutsch');
    expect(element.querySelector('.recu__coordonnees')!.textContent).toContain('Site de Akwa');
    expect(element.querySelector('.recu__coordonnees')!.textContent).toContain('contact@bingdeutsch.cm');
    expect(element.querySelector('.recu__mentions')!.textContent).toContain('Aucun remboursement');
    // Sans logo importé, pas d'appel au logo : celui de Shwo s'affiche.
    expect(element.querySelector('.recu__logo')).toBeNull();
  });
});
