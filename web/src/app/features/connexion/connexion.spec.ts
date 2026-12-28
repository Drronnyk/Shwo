import { TestBed } from '@angular/core/testing';
import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { Connexion } from './connexion';
import { Session } from '../../core/session';
import { CHARGEUR_GOOGLE, ConfigurationBoutonGoogle, IdentiteGoogleApi } from '../../core/google-identite';

describe('Connexion avec Google', () => {
  let configuration: ConfigurationBoutonGoogle | null;
  let connecterAvecGoogle: ReturnType<typeof vi.fn>;

  beforeEach(() => {
    // Le carrousel de photos demande « moins d'animations ? » : on répond oui, pour un test immobile.
    vi.stubGlobal('matchMedia', () => ({ matches: true, addEventListener: () => undefined, removeEventListener: () => undefined }));
    configuration = null;
    connecterAvecGoogle = vi.fn().mockResolvedValue(undefined);
    const google: IdentiteGoogleApi = {
      initialize: (c) => (configuration = c),
      renderButton: () => undefined,
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: CHARGEUR_GOOGLE, useValue: () => Promise.resolve(google) },
        { provide: Session, useValue: { connecterAvecGoogle } },
      ],
    });
  });

  afterEach(() => vi.unstubAllGlobals());

  async function ouvrir() {
    const fixture = TestBed.createComponent(Connexion);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController)
      .expectOne('/api/auth/google/configuration')
      .flush({ clientId: 'shwo.apps.googleusercontent.com' });
    await new Promise((fin) => setTimeout(fin));
    fixture.detectChanges();
    return fixture;
  }

  it('ouvre la session avec le jeton de Google puis entre dans l’application', async () => {
    const naviguer = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = await ouvrir();

    configuration!.callback({ credential: 'jeton-google' });
    await fixture.whenStable();

    expect(connecterAvecGoogle).toHaveBeenCalledWith('jeton-google', undefined);
    expect(naviguer).toHaveBeenCalledWith('/');
  });

  it('affiche l’explication de l’API quand Google n’est pas ouvert à ce compte', async () => {
    connecterAvecGoogle.mockRejectedValue(
      new HttpErrorResponse({
        status: 403,
        error: {
          title: 'interdit',
          status: 403,
          detail: 'La connexion avec Google n’est pas ouverte à votre compte. Utilisez votre mot de passe.',
        },
      }),
    );
    const fixture = await ouvrir();

    configuration!.callback({ credential: 'jeton-google' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent).toContain(
      'La connexion avec Google n’est pas ouverte à votre compte',
    );
  });

  it('fait choisir son centre à qui travaille dans plusieurs, puis y entre', async () => {
    connecterAvecGoogle.mockRejectedValueOnce(
      new HttpErrorResponse({
        status: 409,
        error: { title: 'choix-du-centre', status: 409, centres: [{ id: 'c1', nom: 'BingDeutsch' }, { id: 'c2', nom: 'Goethe Douala' }] },
      }),
    );
    const naviguer = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    const fixture = await ouvrir();
    const page: HTMLElement = fixture.nativeElement;

    configuration!.callback({ credential: 'jeton-google' });
    await fixture.whenStable();
    fixture.detectChanges();

    const centres = [...page.querySelectorAll<HTMLButtonElement>('.centres__choix')];
    expect(centres.map((c) => c.textContent?.trim())).toEqual(['BingDeutsch', 'Goethe Douala']);
    expect(page.querySelector('[role="alert"]')).toBeNull();
    expect(naviguer).not.toHaveBeenCalled();

    centres[1].click();
    await fixture.whenStable();
    expect(connecterAvecGoogle).toHaveBeenLastCalledWith('jeton-google', 'c2');
    expect(naviguer).toHaveBeenCalledWith('/');
  });

  it('propose à qui n’a pas de compte de demander une démo sur la page d’accueil', async () => {
    const fixture = await ouvrir();

    const lien = [...(fixture.nativeElement as HTMLElement).querySelectorAll('a')]
      .find((a) => a.textContent?.trim() === 'Demander une démo');

    expect(lien?.getAttribute('href')).toBe('/#demo');
    expect(lien?.parentElement?.textContent).toContain('Pas encore de compte ?');
  });
});
