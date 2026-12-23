import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { MotDePasseOublie } from './mot-de-passe-oublie';

describe('Mot de passe oublié', () => {
  let serveur: HttpTestingController;

  beforeEach(() => {
    // Le carrousel de photos demande « moins d'animations ? » : on répond oui, pour un test immobile.
    vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: () => undefined, removeEventListener: () => undefined }));
    TestBed.configureTestingModule({ providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()] });
    serveur = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    serveur.verify();
    vi.unstubAllGlobals();
  });

  async function ouvrir() {
    const fixture = TestBed.createComponent(MotDePasseOublie);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    const attendre = async () => {
      await new Promise((r) => setTimeout(r));
      fixture.detectChanges();
    };
    const demander = async (email: string) => {
      const input = element.querySelector<HTMLInputElement>('#email')!;
      input.value = email;
      input.dispatchEvent(new Event('input'));
      element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
      await attendre();
    };
    return { element, attendre, demander };
  }

  it('demande le lien puis invite à regarder ses e-mails, sans dire si le compte existe', async () => {
    const { element, attendre, demander } = await ouvrir();

    await demander(' awa@shwo.cm ');
    const requete = serveur.expectOne('/api/auth/mot-de-passe-oublie');
    expect(requete.request.body).toEqual({ email: 'awa@shwo.cm' });
    requete.flush(null, { status: 202, statusText: 'Accepted' });
    await attendre();

    expect(element.querySelector('h1')!.textContent).toContain('Lien demandé');
    expect(element.textContent).toContain("Si un compte Shwo utilise l'adresse awa@shwo.cm");
  });

  it.each([
    ['', 'Saisissez votre adresse e-mail.'],
    ['awa', "Cette adresse e-mail n'est pas valide."],
  ])('n’envoie rien pour l’adresse « %s »', async (email, message) => {
    const { element, demander } = await ouvrir();

    await demander(email);

    expect(element.textContent).toContain(message);
  });

  it('garde le formulaire et affiche l’erreur quand l’API ne répond pas', async () => {
    const { element, attendre, demander } = await ouvrir();

    await demander('awa@shwo.cm');
    serveur.expectOne('/api/auth/mot-de-passe-oublie').error(new ProgressEvent('error'));
    await attendre();

    expect(element.querySelector('[role="alert"]')).not.toBeNull();
    expect(element.querySelector<HTMLInputElement>('#email')!.value).toBe('awa@shwo.cm');
  });
});
