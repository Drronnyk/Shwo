import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { initiales } from '../format/identite';

/**
 * Le rond aux initiales qui représente une personne :
 *   <shwo-avatar email="awa@shwo.cm" />  → « AW »
 * Décoratif : le nom ou l'adresse est toujours écrit à côté, en texte.
 */
@Component({
  selector: 'shwo-avatar',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { 'aria-hidden': 'true', '[style.--taille-avatar]': 'taille()' },
  template: `{{ lettres() }}`,
  styles: `
    :host {
      display: inline-grid;
      place-items: center;
      flex-shrink: 0;
      width: var(--taille-avatar);
      height: var(--taille-avatar);
      border-radius: 50%;
      background: linear-gradient(140deg, #8a6fc6, #5a3f92);
      box-shadow: 0 0 0 2px var(--surface), 0 0 0 3.5px color-mix(in srgb, var(--amethyste) 35%, transparent);
      color: #ffffff;
      font-size: calc(var(--taille-avatar) * 0.38);
      font-weight: 700;
      letter-spacing: 0.02em;
      user-select: none;
    }
  `,
})
export class Avatar {
  readonly email = input.required<string>();
  readonly taille = input('2.5rem');
  protected readonly lettres = computed(() => initiales(this.email()));
}
