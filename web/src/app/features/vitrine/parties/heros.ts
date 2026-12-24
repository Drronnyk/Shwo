import { ChangeDetectionStrategy, Component } from '@angular/core';
import { SALUTS } from '../contenu';

/** Une couleur de fond par dessin, dans l'ordre du défilé. */
const FONDS = ['soleil', 'lagon', 'corail', 'ciel', 'prairie', 'peche'];

/**
 * Le haut de la page : la promesse, le défilé des saluts, puis l'écran Apprenants qui se redresse au défilement.
 * Le défilé est écrit deux fois pour boucler sans saut ; les lecteurs d'écran n'entendent que la première série.
 */
@Component({
  selector: 'shwo-vitrine-heros',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="aurore" aria-hidden="true"></div>
    <div class="vit-cadre promesse">
      <h1 class="vit-titre titre"><span>Faites parler le monde.</span> <span>Shwo gère le reste.</span></h1>
      <p class="accroche">
        Votre centre de langues a besoin d’un coup de main&nbsp;? Inscriptions, cours, paiements, relances&nbsp;: Shwo s’en
        occupe, vous enseignez.
      </p>
      <div class="actions-heros">
        <a class="vit-bouton vit-bouton--lilas" href="#demo">Demander une démo</a>
        <a class="vit-bouton vit-bouton--blanc" href="#fonctions">Voir ce que fait Shwo</a>
      </div>
    </div>

    <div class="defile">
      <div class="defile__piste">
        @for (serie of [1, 2]; track serie) {
          <ul class="defile__serie" [attr.aria-hidden]="serie === 2 ? 'true' : null">
            @for (salut of saluts; track salut.mot; let i = $index) {
              <li class="salut">
                <span class="salut__mot" [attr.lang]="salut.langue" [style.animation-delay]="-i * 2.3 + 's'">{{ salut.mot }}</span>
                <span class="salut__bulle" [style.background]="salut.dessin ? fond(i) : null">
                  <img [src]="salut.image" alt="" width="200" height="200" />
                </span>
                <img class="vit-drapeau salut__drapeau" [src]="'drapeaux/' + salut.drapeau + '.svg'" alt="" width="48" height="48" />
              </li>
            }
          </ul>
        }
      </div>
    </div>

    <div class="vit-cadre scene">
      <img
        class="scene__ecran"
        src="/images/vitrine/ecran-apprenants.webp"
        alt="L’écran Apprenants de Shwo : la liste des apprenants d’un site, leurs cours et leur situation de paiement"
        width="2040"
        height="1230"
      />
      <div class="scene__carte scene__carte--paiement">
        <span>Paiement reçu</span>
        <strong class="vit-chiffre">50&nbsp;000&nbsp;FCFA</strong>
        <span>Reçu REC-000042 envoyé</span>
      </div>
      <div class="scene__carte scene__carte--inscription">
        <img src="/images/vitrine/dessin-mei.webp" alt="" width="56" height="56" />
        <span><strong>Nouvelle inscription</strong><br />Mei, Français A1</span>
      </div>
    </div>
  `,
  styles: `
    :host { position: relative; display: block; overflow: clip; padding-top: 5.5rem; background: var(--violet-950); color: var(--blanc); }
    .aurore {
      position: absolute; inset: -20%;
      background:
        radial-gradient(34% 38% at 26% 26%, var(--violet-500), transparent),
        radial-gradient(30% 34% at 74% 20%, var(--violet-400), transparent),
        radial-gradient(30% 26% at 52% 52%, var(--violet-500), transparent);
      animation: aurore 18s ease-in-out infinite alternate;
    }
    @keyframes aurore { from { transform: translate(-5%, -2%); } to { transform: translate(6%, 4%) scale(1.16); } }

    .promesse {
      position: relative; display: grid; justify-items: center; gap: 1.75rem;
      padding-block: clamp(2.5rem, 4vw, 4rem) 1.75rem; text-align: center;
    }
    .titre { font-size: clamp(3.4rem, 9.4vw, 8.4rem); line-height: 0.86; }
    .titre span { display: block; }
    .accroche { max-width: 50ch; font-size: clamp(1.125rem, 1.6vw, 1.375rem); color: var(--violet-200); text-wrap: balance; }
    .actions-heros { display: flex; flex-wrap: wrap; justify-content: center; gap: 0.75rem; }

    .defile { position: relative; overflow: hidden; padding-block: 0.75rem; }
    .defile__piste { display: flex; width: max-content; animation: defile 80s linear infinite; }
    .defile:hover .defile__piste { animation-play-state: paused; }
    @keyframes defile { to { transform: translateX(-50%); } }
    .defile__serie { display: flex; gap: 1.75rem; margin: 0; padding: 0 1.75rem 0 0; list-style: none; }
    .salut { position: relative; width: clamp(9.5rem, 14vw, 12.5rem); padding-top: 3.1rem; }
    .salut__bulle { display: block; overflow: hidden; border-radius: 50% 50% 50% 9%; aspect-ratio: 1; }
    .salut__bulle img { display: block; width: 100%; height: 100%; object-fit: cover; }
    .salut__drapeau { position: absolute; right: 0.25rem; bottom: 0; width: 3rem; height: 3rem; }
    .salut__mot {
      position: absolute; z-index: 1; top: 0; left: 35%; padding: 0.5rem 1.1rem; border-radius: 20px 20px 20px 4px;
      background: var(--blanc); color: var(--encre); font-size: 1.125rem; font-weight: 700; white-space: nowrap;
      transform-origin: 0 100%; animation: salut 9s infinite;
    }
    @keyframes salut {
      0% { transform: scale(0); } 5% { transform: scale(1.08); } 8%, 82% { transform: none; } 88%, 100% { transform: scale(0); }
    }

    .scene { position: relative; padding-top: clamp(1.75rem, 4vw, 3.5rem); }
    .scene__ecran {
      display: block; width: 100%; height: auto; border-radius: 22px 22px 0 0;
      box-shadow: 0 0 0 1px var(--violet-700), 0 -20px 120px var(--lueur-marque);
    }
    .scene__carte { position: absolute; box-shadow: 0 24px 50px rgb(17 10 32 / 0.42); animation: flotte 7s ease-in-out infinite; }
    @keyframes flotte { 50% { transform: translateY(-14px); } }
    .scene__carte--paiement {
      top: 34%; right: 0; display: grid; gap: 0.25rem; padding: 1.4rem 1.6rem; border-radius: 26px 26px 6px 26px;
      background: var(--violet-500);
    }
    .scene__carte--paiement strong { font-size: 2.25rem; }
    .scene__carte--inscription {
      bottom: 9%; left: 0; display: flex; align-items: center; gap: 0.9rem; padding: 1.1rem 1.5rem 1.1rem 1.1rem;
      border-radius: 26px 26px 26px 6px; background: var(--blanc); color: var(--encre); animation-delay: -3s;
    }
    .scene__carte--inscription img { border-radius: var(--bulle); background: var(--violet-300); }

    /* L'écran part penché et se redresse en entrant : seulement si le navigateur sait lier une animation au défilement. */
    @supports (animation-timeline: view()) {
      @media (prefers-reduced-motion: no-preference) {
        .scene__ecran {
          transform-origin: 50% 100%; animation: redresse linear both;
          animation-timeline: view(); animation-range: entry 0% entry 70%;
        }
        @keyframes redresse { from { transform: perspective(1400px) rotateX(26deg) scale(0.93); } to { transform: none; } }
      }
    }

    @media (max-width: 820px) {
      .scene { display: grid; gap: 0.75rem; padding-bottom: 2.5rem; }
      .scene__ecran { border-radius: 12px; }
      .scene__carte { position: static; animation: none; }
    }
  `,
})
export class Heros {
  protected readonly saluts = SALUTS;

  protected fond(rang: number): string {
    return `var(--${FONDS[Math.floor(rang / 2) % FONDS.length]})`;
  }
}
