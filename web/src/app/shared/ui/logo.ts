import { ChangeDetectionStrategy, Component, input } from '@angular/core';

/**
 * La marque Shwo : le losange du motif ndop dans un carré violet, puis le nom en serif.
 *   <shwo-logo />                    → marque et nom
 *   <shwo-logo [avecNom]="false" />  → marque seule (barre latérale repliée)
 * Le nom prend la couleur du texte autour : il va sur fond clair comme sur fond de nuit.
 */
@Component({
  selector: 'shwo-logo',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg class="logo__marque" viewBox="0 0 40 40" aria-hidden="true" focusable="false">
      <rect width="40" height="40" rx="11" />
      <path d="M20 7 L33 20 L20 33 L7 20 Z" fill="none" stroke="currentColor" stroke-width="2.4" />
      <path d="M20 14.5 L25.5 20 L20 25.5 L14.5 20 Z" fill="currentColor" />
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
    :host { display: inline-flex; align-items: center; gap: var(--e3); }
    .logo__marque { width: 2.5rem; height: 2.5rem; flex-shrink: 0; color: var(--blanc); }
    .logo__marque rect { fill: #6a4fa0; }
    .logo__textes { display: flex; flex-direction: column; line-height: 1; }
    .logo__nom { font-family: var(--police-titre); font-size: 1.6rem; letter-spacing: -0.01em; }
    .logo__sous-titre { margin-top: 4px; font-size: var(--taille-xs); font-weight: 500; opacity: 0.7; }
  `,
})
export class Logo {
  readonly avecNom = input(true);
  readonly sousTitre = input<string | null>('Centre de langues');
}
