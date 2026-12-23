import { ChangeDetectionStrategy, Component, input } from '@angular/core';

export type TonPastille = 'actif' | 'attente' | 'alerte' | 'neutre';

/**
 * Un état court, lisible d'un coup d'œil : <shwo-pastille ton="actif">Active</shwo-pastille>.
 * Un point de couleur + un mot : l'information ne repose jamais sur la couleur seule.
 */
@Component({
  selector: 'shwo-pastille',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { '[class]': "'pastille pastille--' + ton()" },
  template: `<span class="pastille__point" aria-hidden="true"></span><ng-content />`,
  styles: `
    :host {
      display: inline-flex; align-items: center; gap: var(--e2);
      padding: 2px var(--e3) 2px var(--e2);
      border-radius: 999px;
      font-size: var(--taille-s); font-weight: 500; white-space: nowrap;
      background: var(--lavande); color: var(--encre);
    }
    .pastille__point { width: 7px; height: 7px; border-radius: 50% 50% 50% 1px; background: currentColor; }
    :host(.pastille--actif) { background: var(--vert-fond); color: var(--vert); }
    :host(.pastille--attente) { background: var(--ocre-fond); color: var(--ocre); }
    :host(.pastille--alerte) { background: var(--rouge-fond); color: var(--rouge); }
    :host(.pastille--neutre) { background: var(--lavande); color: var(--texte-doux); }
  `,
})
export class Pastille {
  readonly ton = input<TonPastille>('neutre');
}
