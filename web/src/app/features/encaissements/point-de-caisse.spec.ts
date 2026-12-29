import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { PointDeCaisse, TotauxCaisse } from '../../core/modeles';
import { PageCaisse } from './point-de-caisse';

registerLocaleData(localeFr);

const TOTAUX: TotauxCaisse = { total: 32000, especes: 20000, orangeMoney: 12000, mtnMobileMoney: 0, virementBancaire: 0, operations: 2 };
const POINT: PointDeCaisse = {
  date: '2026-05-20',
  siteId: 's1',
  totaux: TOTAUX,
  parPersonne: [{ nom: 'Awa Ndiaye', totaux: TOTAUX }],
  lignes: [
    { numeroRecu: 'REC-000001', payeur: 'Paul Eto', langueId: 'l1', niveau: 'A1', examen: null, document: null, quantite: null, montant: 20000, mode: 'Especes', reference: null, encaissePar: 'Awa Ndiaye', estAnnulee: false },
    { numeroRecu: 'REC-000002', payeur: 'Paul Eto', langueId: 'l1', niveau: 'A1', examen: null, document: null, quantite: null, montant: 50000, mode: 'Especes', reference: null, encaissePar: null, estAnnulee: true },
    { numeroRecu: 'REC-000003', payeur: 'Rose Abena', langueId: null, niveau: null, examen: null, document: 'Menschen A1', quantite: 2, montant: 12000, mode: 'OrangeMoney', reference: 'OM-1', encaissePar: 'Awa Ndiaye', estAnnulee: false },
  ],
};

describe('Point de caisse', () => {
  let serveur: HttpTestingController;

  async function ouvrir(date?: string) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role: 'Secretaire', siteId: 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(PageCaisse);
    if (date) fixture.componentRef.setInput('date', date);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([{ id: 'l1', nom: 'Anglais', code: 'en', couleur: '#1f6feb', niveaux: [], sitesActifs: ['s1'] }]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    return { element: fixture.nativeElement as HTMLElement, attendre };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('montre le total par mode, par personne, et chaque reçu avec ses annulations', async () => {
    const { element, attendre } = await ouvrir('2026-05-20');
    const requete = serveur.expectOne((r) => r.url === '/api/encaissements/point-de-caisse');
    expect(requete.request.params.get('date')).toBe('2026-05-20');
    requete.flush(POINT);
    await attendre();

    expect(element.querySelector('.totaux__total')!.textContent!.replace(/\s/g, '')).toContain('32000');
    expect(element.querySelector('.personnes tbody')!.textContent).toContain('Awa Ndiaye');
    const recus = Array.from(element.querySelectorAll('.recus tbody tr'));
    expect(recus[0].textContent).toContain('Anglais A1');
    expect(recus[1].textContent).toContain('Annulé');
    expect(recus[1].textContent).toContain('Non précisé');
    expect(recus[2].textContent).toContain('2 × Menschen A1');
  });

  it('ne va pas au-delà d’aujourd’hui, et le dit quand rien n’est entré', async () => {
    const { element, attendre } = await ouvrir();
    serveur.expectOne((r) => r.url === '/api/encaissements/point-de-caisse').flush({ ...POINT, parPersonne: [], lignes: [] });
    await attendre();
    expect(element.querySelector<HTMLButtonElement>('[aria-label="Jour suivant"]')!.disabled).toBe(true);
    expect(element.textContent).toContain('Aucun encaissement ce jour.');
  });
});
