import { ChangeDetectionStrategy, Component } from '@angular/core';
import { ETAPES } from '../contenu';

/** Comment on commence avec Shwo : trois étapes, à côté de trois photos de cours. */
@Component({
  selector: 'shwo-vitrine-demarrage',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="vit-cadre vit-section vit-duo">
      <div class="vit-texte">
        <h2 class="vit-titre">Prêt à démarrer en trois étapes</h2>
        <ol>
          @for (etape of etapes; track etape.titre) {
            <li>
              <span class="numero vit-chiffre" aria-hidden="true">{{ $index + 1 }}</span>
              <div><h3>{{ etape.titre }}</h3><p>{{ etape.detail }}</p></div>
            </li>
          }
        </ol>
      </div>
      <div class="photos">
        <img src="/images/vitrine/cours.webp" alt="Une étudiante debout, son manuel dans les bras, au milieu de sa classe" loading="lazy" />
        <img src="/images/fond/amphitheatre.webp" alt="Des étudiants discutent dans un amphithéâtre" loading="lazy" />
        <img src="/images/fond/tutorat-lagos.webp" alt="Deux personnes travaillent côte à côte devant un ordinateur" loading="lazy" />
        <span class="bulle vit-chiffre" lang="de">Wir fangen an!</span>
      </div>
    </div>
  `,
  styles: `
    :host { display: block; background: var(--brume); }
    ol { display: grid; gap: 1.75rem; margin: 0.75rem 0 0; padding: 0; list-style: none; }
    li { display: flex; gap: 1.25rem; }
    h3 { margin-bottom: 0.25rem; font-size: 1.1875rem; }
    .numero {
      display: grid; flex: none; place-items: center; width: 2.75rem; height: 2.75rem; border-radius: var(--bulle);
      background: var(--violet-200); color: var(--amethyste-fonce); font-size: 1.25rem;
    }
    .photos { position: relative; width: 100%; aspect-ratio: 1; }
    .photos img { position: absolute; object-fit: cover; box-shadow: 0 0 0 8px var(--brume); }
    .photos img:nth-child(1) { top: 0; left: 0; width: 66%; height: 66%; object-position: 62% 50%; border-radius: 50% 50% 50% 8%; }
    .photos img:nth-child(2) { right: 0; bottom: 4%; width: 56%; height: 56%; object-position: 72% 50%; border-radius: 50% 50% 8% 50%; }
    .photos img:nth-child(3) { bottom: 0; left: 8%; width: 32%; height: 32%; object-position: 70% 50%; border-radius: 50% 8% 50% 50%; }
    .bulle {
      position: absolute; top: 10%; right: 2%; padding: 0.8rem 1.5rem; border-radius: 26px 26px 26px 6px;
      background: var(--violet-500); color: var(--blanc); font-size: clamp(1.05rem, 1.6vw, 1.35rem); animation: flotte 7s ease-in-out infinite;
    }
    @keyframes flotte { 50% { transform: translateY(-14px); } }
  `,
})
export class Demarrage {
  protected readonly etapes = ETAPES;
}
