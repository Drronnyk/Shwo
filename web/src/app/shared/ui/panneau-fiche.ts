import {
  ChangeDetectionStrategy, Component, ElementRef, afterNextRender, input, model, output, viewChild,
} from '@angular/core';
import type { IconNode } from 'lucide';
import { X } from 'lucide';
import { Icone } from './icone';

export interface OngletFiche {
  cle: string;
  libelle: string;
  icone: IconNode;
  /** Pas encore construit : affiché grisé, avec « Bientôt ». */
  bientot?: boolean;
}

/**
 * Le panneau d'une fiche, posé par-dessus l'application qui reste visible derrière, estompée :
 *   <shwo-panneau-fiche titre="Aïcha Mbarga" sousTitre="Apprenante, site Akwa" initiales="AM"
 *                       [onglets]="onglets" [(onglet)]="onglet" (fermer)="…">
 *     … le contenu de l'onglet actif …
 *   </shwo-panneau-fiche>
 * En-tête (initiales, nom, description, croix), barre latérale des onglets à gauche, contenu à droite.
 * C'est une boîte modale native : le focus y reste, et la fiche se ferme par la croix, Échap ou un clic à côté.
 */
@Component({
  selector: 'shwo-panneau-fiche',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <dialog #boite class="panneau" aria-labelledby="panneau-titre" (close)="fermer.emit()" (click)="clic($event)">
      <header class="panneau__entete">
        <span class="panneau__initiales" aria-hidden="true">{{ initiales() }}</span>
        <div class="panneau__titres">
          <h2 id="panneau-titre" class="panneau__titre">{{ titre() }}</h2>
          @if (sousTitre()) {
            <p class="panneau__sous-titre">{{ sousTitre() }}</p>
          }
        </div>
        <button type="button" class="panneau__fermer" aria-label="Fermer la fiche" (click)="boite.close()">
          <shwo-icone [icone]="iconeFermer" taille="1.25em" />
        </button>
      </header>

      <div class="panneau__corps">
        <nav class="panneau__onglets" aria-label="Rubriques de la fiche">
          <ul>
            @for (o of onglets(); track o.cle) {
              <li>
                <button
                  type="button"
                  class="panneau__onglet"
                  [class.panneau__onglet--actif]="o.cle === onglet()"
                  [attr.aria-current]="o.cle === onglet() ? 'page' : null"
                  [disabled]="o.bientot"
                  (click)="onglet.set(o.cle)"
                >
                  <shwo-icone [icone]="o.icone" taille="1.2em" />
                  <span class="panneau__libelle">{{ o.libelle }}</span>
                  @if (o.bientot) {
                    <span class="panneau__bientot">Bientôt</span>
                  }
                </button>
              </li>
            }
          </ul>
        </nav>
        <section class="panneau__contenu">
          <ng-content />
        </section>
      </div>
    </dialog>
  `,
  styles: `
    .panneau {
      width: min(76rem, calc(100vw - 4rem));
      max-width: none;
      height: min(52rem, calc(100dvh - 3rem));
      max-height: none;
      margin: auto;
      padding: 0;
      overflow: hidden;
      border: 0;
      border-radius: var(--rayon-scene);
      background: var(--brume);
      color: var(--texte);
      box-shadow: 0 24px 64px -12px rgb(20 10 40 / 0.45);
    }
    .panneau[open] {
      display: flex;
      flex-direction: column;
      animation: panneau-arrivee 220ms ease-out;
    }
    .panneau::backdrop {
      background: rgb(20 12 38 / 0.45);
      backdrop-filter: blur(3px);
    }

    .panneau__entete {
      display: flex;
      align-items: center;
      gap: var(--e4);
      padding: var(--e5) var(--e6);
      border-bottom: 1px solid var(--trait);
      background: linear-gradient(100deg, var(--surface) 55%, var(--lavande));
    }
    .panneau__initiales {
      display: grid;
      place-items: center;
      flex: none;
      width: 4.25rem;
      height: 4.25rem;
      border-radius: var(--rayon-panneau);
      background: var(--degrade-marque);
      color: var(--blanc);
      font-size: 1.6rem;
      font-weight: 700;
      letter-spacing: 0.02em;
    }
    .panneau__titres { flex: 1; min-width: 0; }
    .panneau__titre {
      font-family: var(--police-marque);
      font-size: var(--taille-xl);
      color: var(--encre);
    }
    .panneau__sous-titre { margin-top: 2px; color: var(--texte-doux); }
    .panneau__fermer {
      display: grid;
      place-items: center;
      flex: none;
      align-self: flex-start;
      width: 2.75rem;
      height: 2.75rem;
      border: 1px solid var(--trait);
      border-radius: var(--rayon-controle);
      background: var(--surface);
      color: var(--encre);
      cursor: pointer;
      transition: border-color var(--duree), background-color var(--duree);
    }
    .panneau__fermer:hover { border-color: var(--amethyste); background: var(--lavande); }
    .panneau__fermer:focus-visible { outline: none; box-shadow: var(--focus); }

    .panneau__corps {
      display: grid;
      grid-template-columns: 16rem 1fr;
      flex: 1;
      min-height: 0;
    }
    .panneau__onglets {
      overflow-y: auto;
      padding: var(--e4) var(--e3);
      border-right: 1px solid var(--trait);
      background: var(--surface);
    }
    .panneau__onglets ul {
      display: flex;
      flex-direction: column;
      gap: var(--e1);
      margin: 0;
      padding: 0;
      list-style: none;
    }
    .panneau__onglet {
      display: flex;
      align-items: center;
      gap: var(--e3);
      width: 100%;
      min-height: 2.75rem;
      padding: 0 var(--e3);
      border: 1px solid transparent;
      border-radius: var(--rayon-controle);
      background: none;
      font: inherit;
      color: var(--texte-doux);
      text-align: left;
      cursor: pointer;
      transition: background-color var(--duree), color var(--duree);
    }
    .panneau__onglet:hover:not(:disabled) { background: var(--brume); color: var(--encre); }
    .panneau__onglet:focus-visible { outline: none; box-shadow: var(--focus); }
    .panneau__onglet--actif {
      border-color: var(--trait);
      background: var(--brume);
      color: var(--encre);
      font-weight: 650;
      box-shadow: 0 1px 3px rgb(28 18 54 / 0.08);
    }
    .panneau__onglet--actif shwo-icone { color: var(--amethyste); }
    .panneau__onglet:disabled { cursor: not-allowed; opacity: 0.55; }
    .panneau__libelle { flex: 1; }
    .panneau__bientot {
      padding: 1px var(--e2);
      border-radius: 999px;
      background: var(--lavande);
      font-size: var(--taille-xs);
      font-weight: 600;
    }
    .panneau__contenu {
      overflow-y: auto;
      padding: var(--e6);
    }

    @keyframes panneau-arrivee { from { opacity: 0; transform: translateY(0.75rem) scale(0.985); } }
    @media (prefers-reduced-motion: reduce) { .panneau[open] { animation: none; } }

    /* Sur un téléphone : la fiche prend tout l'écran, les onglets passent en bandeau horizontal. */
    @media (max-width: 800px) {
      .panneau { width: 100vw; height: 100dvh; border-radius: 0; }
      .panneau__entete { padding: var(--e4); }
      .panneau__initiales { width: 3rem; height: 3rem; font-size: 1.15rem; }
      .panneau__corps { grid-template-columns: 1fr; grid-template-rows: auto 1fr; }
      .panneau__onglets { position: relative; overflow-x: auto; padding: var(--e2); border-right: 0; border-bottom: 1px solid var(--trait); }
      .panneau__onglets ul { flex-direction: row; }
      .panneau__onglet { width: auto; white-space: nowrap; }
      .panneau__contenu { padding: var(--e4); }
    }
  `,
})
export class PanneauFiche {
  readonly titre = input.required<string>();
  readonly sousTitre = input<string>();
  readonly initiales = input('');
  readonly onglets = input.required<OngletFiche[]>();
  /** La clé de l'onglet affiché ; lié dans les deux sens : [(onglet)]. */
  readonly onglet = model.required<string>();
  /** La croix, Échap ou un clic à côté du panneau. */
  readonly fermer = output<void>();

  protected readonly iconeFermer = X;
  private readonly boite = viewChild.required<ElementRef<HTMLDialogElement>>('boite');

  constructor() {
    afterNextRender(() => this.boite().nativeElement.showModal());
  }

  /** Un clic sur le voile, autour du panneau, arrive sur la boîte elle-même : on ferme. */
  protected clic(evenement: MouseEvent): void {
    if (evenement.target === this.boite().nativeElement) {
      this.boite().nativeElement.close();
    }
  }
}
