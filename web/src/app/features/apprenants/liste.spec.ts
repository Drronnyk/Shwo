import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { LOCALE_ID } from '@angular/core';
import { provideRouter, Router } from '@angular/router';
import { PageApprenants, Role } from '../../core/modeles';
import { ListeApprenants } from './liste';

const PAGE: PageApprenants = {
  apprenants: [
    {
      id: 'a1', nom: 'Mbarga', prenom: 'Aïcha', telephone: '+237677123456', email: 'aicha@gmail.com', siteId: 's1',
      formations: [{ inscriptionId: 'i1', langueId: 'l1', niveau: 'B1' }], situation: 'EnRetard', resteAPayer: 45000,
    },
    {
      id: 'a2', nom: 'Essomba', prenom: 'Jean', telephone: '+237699887766', email: null, siteId: 's1',
      formations: [], situation: 'SansInscription', resteAPayer: 0,
    },
  ],
  page: 1, taille: 15, totalFiltre: 32, nombreDePages: 3,
  indicateurs: { total: 32, inscrits: 20, enRetard: 4, sansInscription: 12 },
};

describe('Liste des apprenants', () => {
  let serveur: HttpTestingController;

  async function ouvrir(role: Role, entrees: Record<string, string> = {}) {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId: role === 'Directeur' ? null : 's1' },
      }),
    );
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'apprenants', component: ListeApprenants }]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: LOCALE_ID, useValue: 'fr' },
      ],
    });
    serveur = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(ListeApprenants);
    for (const [cle, valeur] of Object.entries(entrees)) {
      fixture.componentRef.setInput(cle, valeur);
    }
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    serveur.expectOne('/api/sites').flush([{ id: 's1', nom: 'Akwa', ville: 'Douala' }]);
    serveur.expectOne('/api/langues').flush([{ id: 'l1', nom: 'Anglais', code: 'en' }]);
    serveur.expectOne('/api/tarifs').flush([]);
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    return { fixture, element, attendre };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
  });

  it('charge la première page du site avec 15 lignes, et affiche lignes et indicateurs', async () => {
    const { element, attendre } = await ouvrir('Secretaire');
    const requete = serveur.expectOne((r) => r.url === '/api/apprenants/liste');
    expect(requete.request.params.get('siteId')).toBe('s1');
    expect(requete.request.params.get('page')).toBe('1');
    expect(requete.request.params.get('taille')).toBe('15');
    requete.flush(PAGE);
    await attendre();

    const lignes = Array.from(element.querySelectorAll('tbody tr')).map((l) => l.textContent ?? '');
    expect(lignes[0]).toContain('Aïcha Mbarga');
    expect(lignes[0]).toContain('Anglais B1');
    expect(lignes[0]).toContain('En retard');
    expect(lignes[1]).toContain('Sans inscription');
    expect(element.querySelector('.indicateurs')!.textContent).toContain('32');
    expect(element.textContent).toContain('1 à 15 sur 32');
  });

  it('demande la page, la taille et les filtres lus dans l’adresse', async () => {
    await ouvrir('Secretaire', { page: '2', taille: '25', q: 'mba', situation: 'EnRetard' });
    const requete = serveur.expectOne((r) => r.url === '/api/apprenants/liste');
    expect(requete.request.params.get('page')).toBe('2');
    expect(requete.request.params.get('taille')).toBe('25');
    expect(requete.request.params.get('q')).toBe('mba');
    expect(requete.request.params.get('situation')).toBe('EnRetard');
    requete.flush({ ...PAGE, page: 2, taille: 25 });
  });

  it('change de taille de page en revenant à la première page', async () => {
    const { element, attendre } = await ouvrir('Secretaire', { page: '3' });
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush({ ...PAGE, page: 3 });
    await attendre();
    const router = TestBed.inject(Router);
    const navigation = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    const choix = element.querySelector<HTMLSelectElement>('#taille')!;
    choix.value = '50';
    choix.dispatchEvent(new Event('change'));

    expect(navigation).toHaveBeenCalledWith([], expect.objectContaining({ queryParams: expect.objectContaining({ taille: 50, page: null }) }));
  });

  it('montre le bouton Nouvel apprenant à la secrétaire, pas à l’enseignant', async () => {
    const secretaire = await ouvrir('Secretaire');
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush(PAGE);
    expect(secretaire.element.querySelector('a[href="/apprenants/nouveau"]')).not.toBeNull();
    serveur.verify();
    sessionStorage.clear();
    TestBed.resetTestingModule();

    const enseignant = await ouvrir('Enseignant');
    serveur.expectOne((r) => r.url === '/api/apprenants/liste').flush(PAGE);
    expect(enseignant.element.querySelector('a[href="/apprenants/nouveau"]')).toBeNull();
  });
});
