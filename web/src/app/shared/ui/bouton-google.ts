import {
  ChangeDetectionStrategy, Component, ElementRef, NgZone, OnInit, computed, effect, inject, output, signal, viewChild,
} from '@angular/core';
import { AuthApi } from '../../core/api/auth-api';
import { CHARGEUR_GOOGLE, IdentiteGoogleApi } from '../../core/google-identite';
import { Theme } from '../../core/theme';

/**
 * Le bouton officiel « Se connecter avec Google », précédé d'un séparateur « ou ».
 * Il ne s'affiche que si l'API connaît un identifiant client Google et que le script de Google se charge :
 * sinon la page de connexion reste exactement comme avant. Il ne fait qu'émettre le jeton d'identité
 * de Google ; c'est la page de connexion qui l'échange contre un jeton Shwo.
 */
@Component({
  selector: 'shwo-bouton-google',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (visible()) {
      <div class="bouton-google">
        <p class="bouton-google__separateur"><span>ou</span></p>
        <div #emplacement class="bouton-google__emplacement"></div>
      </div>
    }
  `,
  styles: `
    .bouton-google {
      display: grid;
      gap: var(--e3);
    }
    .bouton-google__separateur {
      display: flex;
      align-items: center;
      gap: var(--e3);
      margin: 0;
      color: var(--texte-doux);
      font-size: var(--taille-s);
    }
    .bouton-google__separateur::before,
    .bouton-google__separateur::after {
      content: '';
      flex: 1;
      border-top: 1px solid var(--trait);
    }
    .bouton-google__emplacement {
      display: flex;
      justify-content: center;
      min-height: 44px;
    }
  `,
})
export class BoutonGoogle implements OnInit {
  /** Le jeton d'identité signé par Google, après le choix du compte. */
  readonly connecte = output<string>();

  private readonly api = inject(AuthApi);
  private readonly charger = inject(CHARGEUR_GOOGLE);
  private readonly theme = inject(Theme);
  private readonly zone = inject(NgZone);
  private readonly emplacement = viewChild<ElementRef<HTMLElement>>('emplacement');

  /** Google, une fois chargé et configuré pour Shwo. Null : pas de bouton. */
  private readonly google = signal<IdentiteGoogleApi | null>(null);
  protected readonly visible = computed(() => this.google() !== null);

  constructor() {
    // Dès que l'emplacement existe dans la page, Google y dessine son bouton (à nouveau si le thème change).
    effect(() => {
      const google = this.google();
      const element = this.emplacement()?.nativeElement;
      if (google && element) {
        google.renderButton(element, {
          type: 'standard',
          theme: this.theme.mode() === 'sombre' ? 'filled_black' : 'outline',
          size: 'large',
          text: 'signin_with',
          shape: 'pill',
          locale: 'fr',
          width: Math.min(400, Math.max(200, element.clientWidth || 320)),
        });
      }
    });
  }

  async ngOnInit(): Promise<void> {
    try {
      const { clientId } = await this.api.configurationGoogle();
      if (!clientId) {
        return;
      }
      const google = await this.charger();
      google.initialize({
        client_id: clientId,
        // Google appelle hors d'Angular : on y revient pour que l'écran se mette à jour.
        callback: ({ credential }) => this.zone.run(() => this.connecte.emit(credential)),
        auto_select: false,
        ux_mode: 'popup',
        cancel_on_tap_outside: true,
      });
      this.google.set(google);
    } catch {
      // Google injoignable (hors ligne, bloqueur de publicités…) : on garde la connexion par mot de passe seule.
    }
  }
}
