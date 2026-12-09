import { Injectable, effect, signal } from '@angular/core';

export type ModeTheme = 'clair' | 'sombre';

const CLE_STOCKAGE = 'shwo.theme';

/**
 * Clair ou sombre. Le choix est posé sur <html data-theme="…"> : les jetons de couleur de styles.scss
 * changent de valeur, et tous les écrans suivent sans rien savoir du thème.
 * Rangé dans le localStorage (et non le sessionStorage) : c'est un goût de l'utilisateur, pas un secret.
 */
@Injectable({ providedIn: 'root' })
export class Theme {
  readonly mode = signal<ModeTheme>(localStorage.getItem(CLE_STOCKAGE) === 'sombre' ? 'sombre' : 'clair');

  constructor() {
    effect(() => {
      const mode = this.mode();
      document.documentElement.dataset['theme'] = mode;
      localStorage.setItem(CLE_STOCKAGE, mode);
    });
  }

  basculer(): void {
    this.mode.update((mode) => (mode === 'clair' ? 'sombre' : 'clair'));
  }
}
