import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from './app.routes';

describe('Adresse « / »', () => {
  beforeEach(() => {
    sessionStorage.clear();
    TestBed.configureTestingModule({ providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()] });
  });

  it('montre la page d’accueil publique à qui n’est pas connecté', async () => {
    const harnais = await RouterTestingHarness.create('/');

    expect(TestBed.inject(Router).url).toBe('/');
    expect(harnais.routeNativeElement!.tagName).toBe('SHWO-VITRINE');
  });

  it('demande toujours de se connecter pour une page de l’application', async () => {
    // Le carrousel de la connexion demande « moins d'animations ? » : on répond oui, pour un test immobile.
    vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: () => undefined, removeEventListener: () => undefined }));

    await RouterTestingHarness.create('/apprenants');

    expect(TestBed.inject(Router).url).toBe('/connexion?retour=%2Fapprenants');
    vi.unstubAllGlobals();
  });
});
