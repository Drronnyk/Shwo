import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type VarianteBouton = 'principal' | 'secondaire' | 'discret' | 'danger';

/**
 * Bouton de Shwo, posé sur un vrai <button> pour garder le clavier, le focus et les lecteurs d'écran :
 *   <button shwoBouton variante="principal" [chargement]="envoi()">Encaisser</button>
 * Pendant le chargement, le bouton est désactivé et garde sa largeur (pas de saut de mise en page).
 * [desactive]="formulaire.invalid" le grise tant que la saisie n'est pas complète.
 */
@Component({
  selector: 'button[shwoBouton], a[shwoBouton]',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bouton',
    '[class]': "'bouton bouton--' + variante()",
    '[class.bouton--chargement]': 'chargement()',
    '[attr.aria-busy]': 'chargement() || null',
    '[attr.disabled]': 'chargement() || desactive() || null',
  },
  template: `
    <span class="bouton__texte"><ng-content /></span>
    @if (chargement()) {
      <span class="bouton__points" aria-hidden="true"><i></i><i></i><i></i></span>
    }
  `,
  styles: `
    :host {
      position: relative;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      gap: var(--e2);
      min-height: var(--hauteur-bouton);
      padding: 0 var(--marge-bouton);
      white-space: nowrap;
      border: var(--filet) solid transparent;
      border-radius: var(--rayon-controle);
      font: inherit;
      font-weight: var(--graisse-bouton);
      font-size: var(--taille-m);
      text-decoration: none;
      cursor: pointer;
      transition: background-color var(--duree), border-color var(--duree), color var(--duree);
    }
    :host([disabled]) { cursor: not-allowed; opacity: 0.6; }
    :host(:focus-visible) { outline: none; box-shadow: var(--focus); }

    :host(.bouton--principal) { background: var(--amethyste); color: var(--sur-action); }
    :host(.bouton--principal:hover:not([disabled])) { background: var(--amethyste-fonce); }

    :host(.bouton--secondaire) { background: var(--surface); color: var(--amethyste); border-color: var(--trait); }
    :host(.bouton--secondaire:hover:not([disabled])) { border-color: var(--amethyste); }

    :host(.bouton--discret) { background: transparent; color: var(--amethyste); padding: 0 var(--e3); }
    :host(.bouton--discret:hover:not([disabled])) { background: var(--lavande); }

    :host(.bouton--danger) { background: var(--surface); color: var(--rouge); border-color: color-mix(in srgb, var(--rouge) 40%, transparent); }
    :host(.bouton--danger:hover:not([disabled])) { background: var(--rouge-fond); }

    /* Une icône seule, carrée : pour une action secondaire connue (Actualiser). Toujours avec un aria-label. */
    :host(.bouton--icone) { width: var(--hauteur-bouton); padding: 0; }
    .bouton__texte { display: inline-flex; align-items: center; gap: var(--e2); }
    :host(.bouton--chargement) .bouton__texte { visibility: hidden; }
    .bouton__points { position: absolute; display: flex; gap: 4px; }
    .bouton__points i {
      width: 6px; height: 6px; border-radius: 50%; background: currentColor;
      animation: rebond 900ms infinite ease-in-out;
    }
    .bouton__points i:nth-child(2) { animation-delay: 150ms; }
    .bouton__points i:nth-child(3) { animation-delay: 300ms; }
    @keyframes rebond { 0%, 80%, 100% { opacity: 0.25; } 40% { opacity: 1; } }
  `,
})
export class Bouton {
  readonly variante = input<VarianteBouton>('principal');
  readonly chargement = input(false);
  /** Grisé et inactif, par exemple tant qu'un formulaire n'est pas complet. */
  readonly desactive = input(false);
}
