import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { Session } from '../../core/session';
import { Verrouillage } from './verrouillage';

describe('Écran de verrouillage', () => {
  let serveur: HttpTestingController;

  async function ouvrir() {
    // Le carrousel de photos demande si l'utilisateur préfère réduire les animations.
    vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: () => undefined, removeEventListener: () => undefined }));
    sessionStorage.setItem(
      'shwo.session',
      JSON.stringify({
        jeton: null,
        verrouillee: true,
        verrouilleeLe: new Date().toISOString(),
        utilisateur: { id: '1', email: 'awa.ndongo@shwo.cm', role: 'Secretaire', siteId: 's1', centreId: 'c1' },
      }),
    );
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
    const navigation = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const naviguer = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    const fixture = TestBed.createComponent(Verrouillage);
    fixture.componentRef.setInput('retour', '/apprenants');
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    await attendre();
    const element: HTMLElement = fixture.nativeElement;
    const motDePasse = element.querySelector<HTMLInputElement>('#mot-de-passe')!;
    const saisir = (valeur: string) => {
      motDePasse.dispatchEvent(new Event('focus'));
      motDePasse.value = valeur;
      motDePasse.dispatchEvent(new Event('input'));
      element.querySelector('form')!.dispatchEvent(new Event('submit'));
    };
    return { element, attendre, saisir, navigation, naviguer };
  }

  afterEach(() => {
    serveur.verify();
    sessionStorage.clear();
    vi.unstubAllGlobals();
  });

  it('montre le compte verrouillé et ne demande que le mot de passe', async () => {
    const { element } = await ouvrir();
    expect(element.textContent).toContain('awa.ndongo@shwo.cm');
    expect(element.textContent).toContain('Awa');
    expect(element.querySelector('#email')).toBeNull();
  });

  it('ouvre avec un champ vide que le navigateur ne peut pas préremplir', async () => {
    const { element, attendre } = await ouvrir();
    const motDePasse = element.querySelector<HTMLInputElement>('#mot-de-passe')!;

    expect(motDePasse.value).toBe('');
    // Aucun champ « compte » à associer à un mot de passe enregistré, et le champ refuse l'écriture
    // tant que la personne ne l'a pas touché : le remplissage automatique au chargement n'a pas prise.
    expect(element.querySelector('input[autocomplete="username"]')).toBeNull();
    expect(motDePasse.autocomplete).toBe('off');
    expect(motDePasse.readOnly).toBe(true);

    motDePasse.dispatchEvent(new Event('focus'));
    await attendre();
    expect(motDePasse.readOnly).toBe(false);
  });

  it('reprend la session et revient sur la page quittée', async () => {
    const { saisir, attendre, navigation } = await ouvrir();
    saisir('Secretaire2026');

    const connexion = serveur.expectOne('/api/auth/connexion');
    expect(connexion.request.body).toEqual({ email: 'awa.ndongo@shwo.cm', motDePasse: 'Secretaire2026', centreId: 'c1' });
    connexion.flush({ valeur: 'neuf', expiration: new Date(Date.now() + 86_400_000).toISOString() });
    await attendre();
    serveur.expectOne('/api/auth/moi').flush({ id: '1', email: 'awa.ndongo@shwo.cm', role: 'Secretaire', siteId: 's1' });
    await attendre();

    expect(TestBed.inject(Session).estConnecte()).toBe(true);
    expect(navigation).toHaveBeenCalledWith('/apprenants');
  });

  it('signale un mot de passe faux sans quitter l’écran', async () => {
    const { element, saisir, attendre } = await ouvrir();
    saisir('faux');
    serveur.expectOne('/api/auth/connexion').flush({ title: 'refusé', status: 401 }, { status: 401, statusText: 'Unauthorized' });
    await attendre();

    expect(element.querySelector('[role="alert"]')!.textContent).toContain('Mot de passe incorrect');
    expect(TestBed.inject(Session).estVerrouillee()).toBe(true);
  });

  it('permet de changer de compte : la session est fermée et l’on revient à la connexion', async () => {
    const { element, naviguer } = await ouvrir();
    element.querySelector<HTMLButtonElement>('.carte__autre-compte')!.click();

    expect(TestBed.inject(Session).utilisateur()).toBeNull();
    expect(naviguer).toHaveBeenCalledWith(['/connexion']);
  });
});
