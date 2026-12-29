import { ChangeDetectionStrategy, Component, input, signal } from '@angular/core';
import { ListFilter } from 'lucide';
import { Icone } from './icone';

/**
 * Sur téléphone, les choix d'une barre de filtres se replient derrière ce bouton : la liste commence plus haut.
 * À poser dans « .filtres », juste après la recherche. Sur grand écran il n'existe pas et tout reste visible.
 * Le repli lui-même est dans styles/_listes.scss : il se lit dans aria-expanded, la feuille n'a rien à savoir de plus.
 */
@Component({
  selector: 'shwo-bouton-filtres',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <button type="button" class="bouton-filtres" [attr.aria-expanded]="ouvert()" (click)="ouvert.set(!ouvert())">
      <shwo-icone [icone]="icone" taille="1.1em" />
      Filtres
      @if (actifs()) {
        <span class="bouton-filtres__actifs" aria-hidden="true"></span>
        <span class="visuellement-cache">, appliqués</span>
      }
    </button>
  `,
  styles: `
    :host { display: none; }
    @media (max-width: 640px) { :host { display: block; flex: none; } }
    .bouton-filtres {
      display: inline-flex;
      align-items: center;
      gap: var(--e2);
      min-height: 2.75rem;
      padding: 0 var(--e3);
      border: var(--filet) solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      font: inherit;
      font-size: var(--taille-s);
      font-weight: 550;
      color: var(--encre);
      cursor: pointer;
    }
    .bouton-filtres[aria-expanded='true'] { background: var(--lavande); }
    .bouton-filtres:focus-visible { outline: none; box-shadow: var(--focus); }
    .bouton-filtres__actifs { width: 8px; height: 8px; border-radius: 50%; background: var(--amethyste); }
  `,
})
export class BoutonFiltres {
  /** Une recherche ou un choix resserre la liste : un point le rappelle quand les choix sont repliés. */
  readonly actifs = input(false);

  protected readonly icone = ListFilter;
  protected readonly ouvert = signal(false);
}
