import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { Logo } from './logo';

export type FormeChargement = 'bloc' | 'ligne' | 'superpose' | 'page';

const TAILLES: Record<FormeChargement, string> = { bloc: '3rem', ligne: '1.5rem', superpose: '3rem', page: '4rem' };

/**
 * L'indicateur de chargement (« spinner ») de Shwo : le logo qui tourne, et ce qu'on attend.
 *   <shwo-chargement libelle="Chargement des impayés…" />               → au centre d'une zone encore vide
 *   <shwo-chargement forme="ligne" libelle="Recherche…" />              → une ligne, dans un panneau ou un menu
 *   <shwo-chargement forme="superpose" libelle="Actualisation…" />      → par-dessus un contenu déjà affiché, estompé ;
 *                                                                        le parent est en position relative
 *   <shwo-chargement forme="page" libelle="Ouverture de la page…" />    → au centre de l'écran (voir ChargementPage)
 * Il n'apparaît qu'après un court délai : une réponse rapide ne fait rien clignoter.
 * Dans un bouton, c'est [chargement] de shwoBouton qui s'en charge.
 */
@Component({
  selector: 'shwo-chargement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Logo],
  host: {
    role: 'status',
    '[class]': "'chargement chargement--' + forme()",
    '[style.animation-delay.ms]': 'delai()',
  },
  template: `
    <shwo-logo aria-hidden="true" [avecNom]="false" [tourne]="true" [taille]="taille()" />
    <span class="chargement__libelle" [class.visuellement-cache]="logoSeul()">{{ libelle() }}</span>
  `,
  styles: `
    /* visibility, et pas seulement opacity : pendant le délai, les lecteurs d'écran n'annoncent rien non plus. */
    :host { display: flex; align-items: center; color: var(--texte-doux); animation: chargement-apparition 200ms ease-out backwards; }
    @keyframes chargement-apparition { from { opacity: 0; visibility: hidden; } }

    :host(.chargement--bloc) { flex-direction: column; justify-content: center; gap: var(--e4); padding: var(--e6) var(--e5); text-align: center; }
    :host(.chargement--ligne) { gap: var(--e3); font-size: var(--taille-s); }
    /* Le contenu dessous reste lisible et cliquable. */
    :host(.chargement--superpose) { position: absolute; inset: 0; z-index: 2; align-items: flex-start; justify-content: center; padding-top: 5rem; pointer-events: none; }
    :host(.chargement--page) { position: fixed; inset: 0; z-index: 50; justify-content: center; pointer-events: none; }
  `,
})
export class Chargement {
  /** Ce qu'on attend : « Chargement des impayés… ». Toujours lu par les lecteurs d'écran. */
  readonly libelle = input.required<string>();
  readonly forme = input<FormeChargement>('bloc');
  /** Le temps d'attente, en millisecondes, avant de montrer l'indicateur. */
  readonly delai = input(200);

  protected readonly taille = computed(() => TAILLES[this.forme()]);
  protected readonly logoSeul = computed(() => this.forme() === 'superpose' || this.forme() === 'page');
}
