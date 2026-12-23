import { ChangeDetectionStrategy, Component } from '@angular/core';

interface LangueEnseignee {
  nom: string;
  /** Le fichier du drapeau, copié depuis flag-icons au build : drapeaux/es.svg. */
  pays: string;
}

/** Les langues enseignées au centre, dans l'ordre du défilement. */
const LANGUES: LangueEnseignee[] = [
  { nom: 'Espagnol', pays: 'es' },
  { nom: 'Français', pays: 'fr' },
  { nom: 'Anglais', pays: 'gb' },
  { nom: 'Allemand', pays: 'de' },
  { nom: 'Italien', pays: 'it' },
];

/**
 * Un mini carrousel en haut de chaque page : les drapeaux des langues enseignées défilent en boucle.
 * La série est écrite deux fois : quand la première sort à gauche, la seconde a pris exactement sa place,
 * et l'animation repart sans saut. Le défilement s'arrête au survol, et pas du tout si le système
 * demande moins d'animations. Les lecteurs d'écran entendent la liste des langues une seule fois.
 */
@Component({
  selector: 'shwo-drapeaux-langues',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="drapeaux" role="img" [attr.aria-label]="libelle">
      <div class="drapeaux__piste">
        @for (serie of [1, 2]; track serie) {
          <div class="drapeaux__serie" [attr.aria-hidden]="serie === 2 ? 'true' : null">
            @for (langue of langues; track langue.pays) {
              <img
                class="drapeaux__drapeau"
                [src]="'drapeaux/' + langue.pays + '.svg'"
                alt=""
                [attr.title]="langue.nom"
                width="24"
                height="18"
              />
            }
          </div>
        }
      </div>
    </div>
  `,
  styles: `
    :host { display: flex; min-width: 0; }
    .drapeaux {
      width: 9.5rem;
      overflow: hidden;
      padding: var(--e1) 0;
      /* Les drapeaux apparaissent et disparaissent en fondu sur les bords. */
      mask-image: linear-gradient(to right, transparent, #000 1rem, #000 calc(100% - 1rem), transparent);
    }
    .drapeaux__piste { display: flex; width: max-content; animation: drapeaux-defilement 14s linear infinite; }
    .drapeaux:hover .drapeaux__piste { animation-play-state: paused; }
    .drapeaux__serie { display: flex; gap: var(--e2); padding-right: var(--e2); }
    .drapeaux__drapeau {
      display: block;
      width: 1.125rem;
      height: auto;
      aspect-ratio: 4 / 3;
      border-radius: 2px;
      box-shadow: 0 0 0 1px var(--trait);
    }
    @keyframes drapeaux-defilement { to { transform: translateX(-50%); } }
    @media (prefers-reduced-motion: reduce) {
      .drapeaux { width: auto; mask-image: none; }
      .drapeaux__piste { animation: none; }
      .drapeaux__serie[aria-hidden] { display: none; }
    }
  `,
})
export class DrapeauxLangues {
  protected readonly langues = LANGUES;
  protected readonly libelle = `Langues enseignées : ${LANGUES.map((l) => l.nom.toLowerCase()).join(', ')}`;
}
