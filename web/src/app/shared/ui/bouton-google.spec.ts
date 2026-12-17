import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { BoutonGoogle } from './bouton-google';
import { CHARGEUR_GOOGLE, ConfigurationBoutonGoogle, IdentiteGoogleApi, OptionsBoutonGoogle } from '../../core/google-identite';

/** Google simulé : on garde ce que le composant lui demande, et on peut « cliquer » à la place de l’utilisateur. */
class FauxGoogle implements IdentiteGoogleApi {
  configuration: ConfigurationBoutonGoogle | null = null;
  rendu: { element: HTMLElement; options: OptionsBoutonGoogle } | null = null;

  initialize(configuration: ConfigurationBoutonGoogle): void {
    this.configuration = configuration;
  }

  renderButton(element: HTMLElement, options: OptionsBoutonGoogle): void {
    this.rendu = { element, options };
  }

  repondre(jeton: string): void {
    this.configuration!.callback({ credential: jeton });
  }
}

@Component({
  imports: [BoutonGoogle],
  template: `<shwo-bouton-google (connecte)="recu.set($event)" />`,
})
class Hote {
  readonly recu = signal<string | null>(null);
}

describe('BoutonGoogle', () => {
  let google: FauxGoogle;
  let chargements: number;
  let scriptBloque: boolean;
  let serveur: HttpTestingController;

  beforeEach(() => {
    google = new FauxGoogle();
    chargements = 0;
    scriptBloque = false;
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: CHARGEUR_GOOGLE,
          useValue: () => {
            chargements++;
            return scriptBloque ? Promise.reject(new Error('bloqué')) : Promise.resolve(google);
          },
        },
      ],
    });
    serveur = TestBed.inject(HttpTestingController);
  });

  afterEach(() => serveur.verify());

  async function afficher(clientId: string | null) {
    const fixture = TestBed.createComponent(Hote);
    fixture.detectChanges();
    serveur.expectOne('/api/auth/google/configuration').flush({ clientId });
    // Laisse finir le chargement (simulé) de Google, puis le dessin du bouton dans son emplacement.
    await new Promise((fin) => setTimeout(fin));
    fixture.detectChanges();
    await fixture.whenStable();
    return fixture;
  }

  it('affiche le bouton officiel de Google avec l’identifiant client de Shwo', async () => {
    const fixture = await afficher('shwo.apps.googleusercontent.com');

    expect(google.configuration?.client_id).toBe('shwo.apps.googleusercontent.com');
    expect(google.configuration?.auto_select).toBe(false);
    expect(google.rendu?.options.locale).toBe('fr');
    expect(fixture.nativeElement.textContent).toContain('ou');
  });

  it('transmet le jeton d’identité renvoyé par Google', async () => {
    const fixture = await afficher('shwo.apps.googleusercontent.com');

    google.repondre('jeton-google');

    expect(fixture.componentInstance.recu()).toBe('jeton-google');
  });

  it('reste invisible, sans charger Google, quand l’identifiant client n’est pas configuré', async () => {
    const fixture = await afficher(null);

    expect(chargements).toBe(0);
    expect(fixture.nativeElement.querySelector('.bouton-google')).toBeNull();
  });

  it('reste invisible si le script de Google ne se charge pas (hors ligne, bloqueur…)', async () => {
    scriptBloque = true;
    const fixture = await afficher('shwo.apps.googleusercontent.com');

    expect(fixture.nativeElement.querySelector('.bouton-google')).toBeNull();
  });
});
