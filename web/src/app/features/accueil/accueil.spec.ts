import { LOCALE_ID } from '@angular/core';
import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { Role } from '../../core/modeles';
import { Accueil } from './accueil';

registerLocaleData(localeFr);

describe('Accueil', () => {
  let serveur: HttpTestingController;

  beforeAll(() => {
    vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: () => undefined, removeEventListener: () => undefined }));
  });
  afterAll(() => vi.unstubAllGlobals());

  async function ouvrir(role: Role, sites = [{ id: 's1', nom: 'Akwa', ville: 'Douala' }]) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'awa@shwo.cm', role, siteId: role === 'Directeur' ? null : 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting(), { provide: LOCALE_ID, useValue: 'fr' }],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(Accueil);
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush(sites);
    serveur.expectOne('/api/langues').flush([{ id: 'l1', nom: 'Anglais', code: 'en', niveaux: [], sitesActifs: [] }]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    return { attendre, element: fixture.nativeElement as HTMLElement };
  }

  const dossier = (i: number) => ({
    inscriptionId: `i${i}`, nom: `Nom${i}`, prenom: 'Aïcha', langueId: 'l1', niveau: 'B1', joursDeRetard: i, montantEnRetard: 1000,
  });

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('montre au secrétariat les cinq premiers dossiers à relancer et les derniers encaissements', async () => {
    const { attendre, element } = await ouvrir('Secretaire');
    serveur.expectOne('/api/impayes?siteId=s1').flush({ dossiers: [1, 2, 3, 4, 5, 6].map(dossier), montantTotal: 6000 });
    serveur.expectOne('/api/encaissements?siteId=s1&page=1&taille=15').flush({
      lignes: [{ paiementId: 'p1', inscriptionId: 'i9', nom: 'Talla', prenom: 'Carine', datePaiement: '2026-12-23', mode: 'OrangeMoney', montant: 50000 }],
    });
    await attendre();

    const [relances, encaissements] = Array.from(element.querySelectorAll('.journee section'));
    expect(relances.querySelectorAll('li').length).toBe(5);
    expect(relances.textContent).toContain('Anglais B1, 1 jour de retard');
    expect(encaissements.querySelector('a[href="/inscriptions/i9"]')!.textContent).toContain('23 décembre, Orange Money');
    expect(element.querySelector('.bienvenue__actions a')!.getAttribute('href')).toBe('/inscriptions?nouvelle=1');
    element.querySelector<HTMLButtonElement>('.bienvenue__actions button')!.click();
    expect(TestBed.inject(FicheOuverte).demande()).toEqual({ type: 'apprenant', id: null, edition: false });
  });

  it('dit clairement qu’il n’y a rien à relancer, ou que la liste n’a pas pu être chargée', async () => {
    const { attendre, element } = await ouvrir('Secretaire');
    serveur.expectOne('/api/impayes?siteId=s1').flush({ dossiers: [], montantTotal: 0 });
    serveur.expectOne((r) => r.url === '/api/encaissements').flush(null, { status: 500, statusText: 'Erreur' });
    await attendre();

    expect(element.textContent).toContain('Aucun dossier en retard de paiement.');
    expect(element.querySelector('[role="alert"]')!.textContent).toContain('Les encaissements n’ont pas pu être chargés');
  });

  it('guide le directeur d’un centre sans site vers la création du premier, au lieu de charger sans fin', async () => {
    const { element } = await ouvrir('Directeur', []);

    expect(element.textContent).toContain('Commencez par votre premier site');
    expect(element.querySelector('a[href="/sites?nouveau=1"]')).not.toBeNull();
    expect(element.textContent).not.toContain('Chargement');
    expect(element.querySelector('.bienvenue__actions')).toBeNull();
  });

  it('ne demande pas les paiements pour un enseignant et lui propose ce qu’il peut consulter', async () => {
    const { element } = await ouvrir('Enseignant');
    // serveur.verify() échouerait sur un appel aux impayés ou aux encaissements.
    expect(element.querySelector('.journee')).toBeNull();
    expect(element.querySelector('.bienvenue__actions')).toBeNull();
    expect(element.textContent).toContain('Consulter les apprenants du site');
    // La bannière salue, sans expliquer à chacun son propre métier.
    expect(element.querySelector('.bienvenue__mission')).toBeNull();
  });
});
