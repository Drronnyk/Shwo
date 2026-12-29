import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { Role, TableauDeBord as Donnees } from '../../core/modeles';
import { TableauDeBord } from './tableau-de-bord';

const mois = (annee: number, m: number, recettes: number, nouvellesInscriptions: number) => ({ annee, mois: m, recettes, nouvellesInscriptions });

const DONNEES: Donnees = {
  date: '2026-12-12',
  siteId: 's1',
  periode: 'Mois',
  debut: '2026-12-01',
  fin: '2026-12-31',
  finances: { recettes: 450_000, recettesPeriodePrecedente: 400_000, nombrePaiements: 18, especes: 250_000, orangeMoney: 150_000, mtnMobileMoney: 50_000, virementBancaire: 0, cours: 420_000, documents: 30_000 },
  impayes: { montant: 60_000, dossiers: 3, frais: 20_000, cours: 40_000 },
  effectifs: {
    nouvellesInscriptions: 6, nouvellesPeriodePrecedente: 0, actives: 42, suspendues: 2,
    termineesSurLaPeriode: 5, niveauFini: 3, finissentBientot: 4, apprenantsActifs: 38,
  },
  evolution: Array.from({ length: 12 }, (_, i) => mois(2026, i + 1, 30_000 * (i + 1), i)),
  parLangue: [{ langueId: 'l1', actives: 30 }, { langueId: 'l2', actives: 12 }],
  parSite: [
    { siteId: 's1', nom: 'Akwa', apprenantsActifs: 38, inscriptionsActives: 42, recettes: 450_000, impayes: 60_000 },
    { siteId: 's2', nom: 'Bonapriso', apprenantsActifs: 19, inscriptionsActives: 20, recettes: 210_000, impayes: 0 },
  ],
};

describe('Tableau de bord', () => {
  let serveur: HttpTestingController;

  async function ouvrir(role: Role, siteId: string | null) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);

    const fixture = TestBed.createComponent(TableauDeBord);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([
      { id: 's1', nom: 'Akwa', ville: 'Douala' },
      { id: 's2', nom: 'Bonapriso', ville: 'Douala' },
    ]);
    serveur.expectOne('/api/langues').flush([
      { id: 'l1', nom: 'Anglais', code: 'en', couleur: '#1f6feb', niveaux: [], sitesActifs: [] },
      { id: 'l2', nom: 'Allemand', code: 'de', couleur: '#d1242f', niveaux: [], sitesActifs: [] },
    ]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    return { fixture, element: fixture.nativeElement as HTMLElement, attendre };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('montre les chiffres du mois en cours pour le site affiché', async () => {
    const { element, attendre } = await ouvrir('Directeur', null);
    const requete = serveur.expectOne((r) => r.url === '/api/tableau-de-bord');
    expect(requete.request.params.get('siteId')).toBe('s1');
    expect(requete.request.params.get('periode')).toBe('Mois');
    expect(requete.request.params.has('date')).toBe(false);
    requete.flush(DONNEES);
    await attendre();

    const texte = element.textContent!.replace(/\s+/g, ' ');
    expect(element.querySelector('h1')!.textContent).toContain('Tableau de bord');
    expect(texte).toContain('Site Akwa · Décembre 2026');
    expect(element.querySelector('.cle__vedette')!.textContent!.replace(/\s/g, ' ')).toContain('450 000');
    expect(texte).toContain('+13 % par rapport à novembre 2026');
    expect(texte).toMatch(/Cours 420.000 FCFA\s*Documents 30.000 FCFA/);
    expect(texte).toContain('3 dossiers à relancer');
    expect(texte).toContain('Frais 33 %');
    // Pas d'inscription le mois d'avant : on ne calcule pas de pourcentage.
    expect(element.querySelectorAll('.cle')[3].textContent).not.toContain('%');
    expect(texte).toContain('4 niveaux finissent');
  });

  it('nomme chaque langue avec sa couleur et compare les sites pour le directeur', async () => {
    const { element, attendre } = await ouvrir('Directeur', null);
    serveur.expectOne((r) => r.url === '/api/tableau-de-bord').flush(DONNEES);
    await attendre();

    const legendes = Array.from(element.querySelectorAll('shwo-anneau')).map((a) => a.textContent!.replace(/\s+/g, ' '));
    expect(legendes[0]).toContain('Espèces');
    expect(legendes[0]).toContain('56 %');
    expect(legendes[1]).toContain('Anglais');
    expect(legendes[1]).toContain('71 %');
    expect(element.querySelector('.site--courant')!.textContent).toContain('Akwa');
    expect(element.querySelectorAll('shwo-comparaison-sites li')).toHaveLength(2);
  });

  it('passe au trimestre, puis au trimestre précédent', async () => {
    const { element, attendre } = await ouvrir('Directeur', null);
    serveur.expectOne((r) => r.url === '/api/tableau-de-bord').flush(DONNEES);
    await attendre();

    (Array.from(element.querySelectorAll<HTMLButtonElement>('[role=radio]')).find((b) => b.textContent!.includes('Trimestre')))!.click();
    await attendre();
    const trimestre = serveur.expectOne((r) => r.url === '/api/tableau-de-bord');
    expect(trimestre.request.params.get('periode')).toBe('Trimestre');
    trimestre.flush({ ...DONNEES, periode: 'Trimestre', debut: '2026-10-01', fin: '2026-12-31' });
    await attendre();
    expect(element.textContent).toContain('4e trimestre 2026');
    // On ne va pas au-delà d'aujourd'hui.
    expect(element.querySelector<HTMLButtonElement>('[aria-label="Période suivante"]')!.disabled).toBe(true);

    element.querySelector<HTMLButtonElement>('[aria-label="Période précédente"]')!.click();
    await attendre();
    const precedent = serveur.expectOne((r) => r.url === '/api/tableau-de-bord');
    expect(precedent.request.params.get('date')).toBe('2026-07-01');
    precedent.flush({ ...DONNEES, periode: 'Trimestre', debut: '2026-07-01', fin: '2026-09-30' });
    await attendre();
    expect(element.textContent).toContain('Revenir à aujourd’hui');
  });

  it('montre à la secrétaire son site, sans la comparaison des sites', async () => {
    const { element, attendre } = await ouvrir('Secretaire', 's2');
    const requete = serveur.expectOne((r) => r.url === '/api/tableau-de-bord');
    expect(requete.request.params.get('siteId')).toBe('s2');
    requete.flush({ ...DONNEES, siteId: 's2', parSite: null });
    await attendre();

    expect(element.textContent).toContain('Site Bonapriso');
    expect(element.querySelector('shwo-comparaison-sites')).toBeNull();
  });
});
