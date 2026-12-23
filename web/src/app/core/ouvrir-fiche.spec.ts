import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, convertToParamMap, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { FicheOuverte } from './fiche-ouverte';
import { ouvrirFiche } from './ouvrir-fiche';

describe('Ancienne adresse d’une fiche', () => {
  function executer(role: string, garde = ouvrirFiche('membre', '/personnel', { edition: true, roles: ['Directeur'] }), id: string | null = 'm1') {
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: { valeur: 'j', expiration: new Date(Date.now() + 86_400_000).toISOString() },
        utilisateur: { id: 'u1', email: 'a@shwo.cm', role, siteId: role === 'Directeur' ? null : 's1' },
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const route = { paramMap: convertToParamMap(id ? { id } : {}) } as ActivatedRouteSnapshot;
    const resultat = TestBed.runInInjectionContext(() => garde(route, {} as RouterStateSnapshot)) as UrlTree;
    return { url: TestBed.inject(Router).serializeUrl(resultat), fiche: TestBed.inject(FicheOuverte) };
  }

  afterEach(() => sessionStorage.clear());

  it('mène à la liste et ouvre la fiche par-dessus', () => {
    const { url, fiche } = executer('Directeur');
    expect(url).toBe('/personnel');
    expect(fiche.demande()).toEqual({ type: 'membre', id: 'm1', edition: true });
  });

  it('sans identifiant (…/nouveau), ouvre le formulaire vide par-dessus la liste', () => {
    const { url, fiche } = executer('Secretaire', ouvrirFiche('apprenant', '/apprenants', { roles: ['Directeur', 'Secretaire'] }), null);
    expect(url).toBe('/apprenants');
    expect(fiche.demande()).toEqual({ type: 'apprenant', id: null, edition: false });
  });

  it('n’ouvre rien pour un rôle qui n’y a pas droit, et ramène à l’accueil', () => {
    const { url, fiche } = executer('Secretaire');
    expect(url).toBe('/');
    expect(fiche.demande()).toBeNull();
  });
});
