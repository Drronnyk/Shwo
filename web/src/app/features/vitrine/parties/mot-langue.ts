import { ChangeDetectionStrategy, Component } from '@angular/core';
import { LANGUE_EN_TOUTES_LANGUES } from '../contenu';

/** « Shwo veut dire langue » : le mot tourne de langue en langue, entouré de drapeaux. */
@Component({
  selector: 'shwo-vitrine-mot-langue',
  changeDetection: ChangeDetectionStrategy.OnPush,
  // La position de chaque mot dépend de leur nombre : une animation par étapes, un cran par mot.
  host: { '[style.--mots]': 'mots.length' },
  template: `
    <div class="ciel" aria-hidden="true">
      @for (pays of ciel; track pays) {
        <img class="vit-drapeau" [src]="'drapeaux/' + pays + '.svg'" alt="" width="80" height="80" />
      }
    </div>
    <div class="vit-cadre contenu">
      <h2 class="vit-titre titre">
        Shwo veut dire <span class="visuellement-cache">langue</span>
        <span class="fenetre" aria-hidden="true">
          <span class="rouleau">
            @for (m of [...mots, mots[0]]; track $index) {
              <span class="mot"><img class="vit-drapeau" [src]="'drapeaux/' + m.drapeau + '.svg'" alt="" />{{ m.mot }}</span>
            }
          </span>
        </span>
      </h2>
      <p>C’est un mot bantou. Nous l’avons choisi parce qu’apprendre une langue, c’est ouvrir une porte sur l’autre.</p>
    </div>
  `,
  styles: `
    :host { position: relative; display: block; overflow: clip; background: radial-gradient(60% 80% at 50% 50%, var(--violet-100), var(--blanc)); }
    .contenu {
      position: relative; display: grid; justify-items: center; gap: 1.6rem;
      padding-block: clamp(5.5rem, 8vw, 7.5rem); text-align: center;
    }
    .titre { font-size: clamp(2.5rem, 5.8vw, 5rem); line-height: 1.1; }
    p { max-width: 44ch; font-size: 1.125rem; text-wrap: balance; }
    .fenetre { display: block; height: 1.2em; overflow: hidden; color: var(--amethyste); }
    /* Le premier mot est répété à la fin : le rouleau revient au début sans qu'on le voie. */
    .rouleau {
      display: flex; flex-direction: column; align-items: center;
      animation: rouleau calc(var(--mots) * 2s) steps(var(--mots)) infinite;
    }
    @keyframes rouleau { to { transform: translateY(calc(-100% * var(--mots) / (var(--mots) + 1))); } }
    .mot { display: flex; align-items: center; gap: 0.25em; height: 1.2em; animation: mot 2s cubic-bezier(0.2, 0.9, 0.3, 1.2) infinite; }
    @keyframes mot { from { transform: translateY(60%) rotate(4deg); } 22% { transform: none; } }
    .mot img { width: 0.68em; height: 0.68em; }

    .ciel img { position: absolute; width: 3.9rem; height: 3.9rem; box-shadow: 0 0 0 4px var(--blanc), 0 14px 34px rgb(63 29 130 / 0.24); animation: flotte 7s ease-in-out infinite; }
    @keyframes flotte { 50% { transform: translateY(-14px); } }
    .ciel img:nth-child(1) { top: 14%; left: 5%; }
    .ciel img:nth-child(2) { top: 56%; left: 11%; scale: 0.8; animation-delay: -1.3s; }
    .ciel img:nth-child(3) { bottom: 6%; left: 3%; scale: 0.65; animation-delay: -2.6s; }
    .ciel img:nth-child(4) { top: 5%; left: 25%; scale: 0.7; animation-delay: -3.9s; }
    .ciel img:nth-child(5) { top: 12%; right: 5%; animation-delay: -5.2s; }
    .ciel img:nth-child(6) { top: 5%; right: 22%; scale: 0.7; animation-delay: -0.6s; }
    .ciel img:nth-child(7) { top: 54%; right: 11%; scale: 0.8; animation-delay: -1.9s; }
    .ciel img:nth-child(8) { right: 2%; bottom: 6%; animation-delay: -3.2s; }
    .ciel img:nth-child(9) { right: 26%; bottom: 6%; scale: 0.6; animation-delay: -4.5s; }
    .ciel img:nth-child(10) { bottom: 6%; left: 25%; scale: 0.6; animation-delay: -5.8s; }

    /* Sur téléphone, les drapeaux se rangent au-dessus et au-dessous du texte. */
    @media (max-width: 820px) {
      .ciel img { width: 2.75rem; height: 2.75rem; }
      .ciel img:nth-child(1), .ciel img:nth-child(4), .ciel img:nth-child(5) { top: 1.4rem; }
      .ciel img:nth-child(2), .ciel img:nth-child(6), .ciel img:nth-child(7) { display: none; }
    }
  `,
})
export class MotLangue {
  protected readonly mots = LANGUE_EN_TOUTES_LANGUES;
  /** Le Cameroun d'abord : c'est là que Shwo est né. */
  protected readonly ciel = ['cm', 'de', 'kr', 'arab', 'cn', 'jp', 'es', 'gb', 'tr', 'pt'];
}
