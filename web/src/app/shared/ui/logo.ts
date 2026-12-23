import { ChangeDetectionStrategy, Component, input } from '@angular/core';

let prochainId = 0;

/**
 * La marque Shwo : deux bulles de dialogue dans un carré arrondi en dégradé violet, puis le nom.
 * Deux voix qui se répondent : une langue, c'est d'abord une conversation.
 *   <shwo-logo />                    → icône, nom et sous-titre
 *   <shwo-logo [sousTitre]="null" /> → icône et nom
 *   <shwo-logo [avecNom]="false" />  → icône seule (barre latérale repliée)
 * Le nom prend la couleur du texte autour : il va sur fond clair comme sur fond de nuit.
 * La géométrie est celle de `scripts/marque/generer.py`, qui produit le favicon et les icônes d'application.
 */
@Component({
  selector: 'shwo-logo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[style.--taille-logo]': 'taille()' },
  template: `
    <svg class="logo__icone" viewBox="0 0 120 120" aria-hidden="true" focusable="false">
      <defs>
        <linearGradient [id]="idDegrade" x1="30" y1="0" x2="90" y2="120" gradientUnits="userSpaceOnUse">
          <stop offset="0" stop-color="#3f1d82" />
          <stop offset=".55" stop-color="#6439d2" />
          <stop offset="1" stop-color="#ddd1f9" />
        </linearGradient>
      </defs>
      <rect width="120" height="120" rx="28" [attr.fill]="'url(#' + idDegrade + ')'" />
      <path d="M96 88V66a22 22 0 0 0-44 0a22 22 0 0 0 22 22Z" fill="#fff" fill-opacity=".6" />
      <path d="M24 76V54a22 22 0 0 1 44 0a22 22 0 0 1-22 22Z" fill="#fff" />
    </svg>
    @if (avecNom()) {
      <span class="logo__textes">
        <span class="logo__nom">Shwo</span>
        @if (sousTitre()) {
          <span class="logo__sous-titre">{{ sousTitre() }}</span>
        }
      </span>
    } @else {
      <span class="visuellement-cache">Shwo</span>
    }
  `,
  styles: `
    :host { display: inline-flex; align-items: center; gap: calc(var(--taille-logo) * 0.3); }
    .logo__icone { width: var(--taille-logo); height: var(--taille-logo); flex-shrink: 0; }
    .logo__textes { display: flex; flex-direction: column; line-height: 1; }
    .logo__nom {
      font-family: var(--police-marque);
      font-size: calc(var(--taille-logo) * 0.6);
      font-weight: var(--graisse-marque);
      letter-spacing: -0.03em;
    }
    .logo__sous-titre { margin-top: 5px; font-size: var(--taille-xs); font-weight: 500; opacity: 0.7; }
  `,
})
export class Logo {
  readonly avecNom = input(true);
  readonly sousTitre = input<string | null>('Centre de langues');
  /** Le côté de l'icône ; le nom et l'espace suivent la même mesure. */
  readonly taille = input('2rem');
  protected readonly idDegrade = `shwo-degrade-${prochainId++}`;
}
