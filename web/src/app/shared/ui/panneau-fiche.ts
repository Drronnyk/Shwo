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
  /** Un nombre affiché à côté du libellé (ex. 4 niveaux). */
  compteur?: number | null;
  /** Une pastille rouge : l'onglet demande de l'attention. */
  alerte?: boolean;
  /** Pas encore construit : affiché grisé, avec « Bientôt ». */
  bientot?: boolean;
  /** Pas encore accessible (une étape d'avant n'est pas faite) : grisé, sans « Bientôt ». */
  desactive?: boolean;
}

/**
 * La fiche d'un apprenant, d'un membre du personnel ou d'une langue : un volet qui glisse depuis la droite,
 * par-dessus l'application qui reste visible à gauche, estompée.
 *   <shwo-panneau-fiche titre="Aïcha Mbarga" sousTitre="Apprenante, site Akwa" initiales="AM"
 *                       [onglets]="onglets" [(onglet)]="onglet" (fermer)="…">
 *     <button panneauAction …>Modifier</button>
 *     … le contenu de l'onglet actif …
 *   </shwo-panneau-fiche>
 * En-tête (drapeau ou initiales, nom, description, actions, croix), onglets en bandeau, puis le contenu,
 * et un pied facultatif (éléments marqués panneauPied) pour l'action d'un assistant.
 * C'est une boîte modale native : le focus y reste, et la fiche se ferme par la croix, Échap ou un clic à côté.
 */
@Component({
  selector: 'shwo-panneau-fiche',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <dialog #boite class="panneau" aria-labelledby="panneau-titre" (close)="fermer.emit()" (click)="clic($event)">
      <div class="panneau__cadre" [style.--couleur-fiche]="couleur()">
        <header class="panneau__entete">
          @if (drapeau(); as d) {
            <img class="panneau__drapeau" [src]="'drapeaux/' + d + '.svg'" alt="" width="48" height="36" />
          } @else {
            <span class="panneau__initiales" aria-hidden="true">{{ initiales() }}</span>
          }
          <div class="panneau__titres">
            <h2 id="panneau-titre" class="panneau__titre">
              {{ titre() }}
              @if (badge(); as b) {
                <span class="panneau__badge">{{ b }}</span>
              }
            </h2>
            @if (sousTitre()) {
              <p class="panneau__sous-titre">{{ sousTitre() }}</p>
            }
          </div>
          <div class="panneau__actions">
            <ng-content select="[panneauAction]" />
            <button type="button" class="panneau__fermer" aria-label="Fermer la fiche" (click)="boite.close()">
              <shwo-icone [icone]="iconeFermer" taille="1.25em" />
            </button>
          </div>
        </header>

        <nav class="panneau__onglets" aria-label="Rubriques de la fiche">
          <ul>
            @for (o of onglets(); track o.cle) {
              <li>
                <button
                  type="button"
                  class="panneau__onglet"
                  [class.panneau__onglet--actif]="o.cle === onglet()"
                  [attr.aria-current]="o.cle === onglet() ? 'page' : null"
                  [disabled]="o.bientot || o.desactive"
                  (click)="onglet.set(o.cle)"
                >
                  <shwo-icone [icone]="o.icone" taille="1.1em" />
                  <span class="panneau__libelle">{{ o.libelle }}</span>
                  @if (o.compteur !== undefined && o.compteur !== null) {
                    <span class="panneau__compteur">{{ o.compteur }}</span>
                  }
                  @if (o.alerte) {
                    <span class="panneau__alerte" aria-hidden="true"></span>
                    <span class="visuellement-cache">, demande votre attention</span>
                  }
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
        <!-- Un pied fixe, facultatif : l'action qui fait passer à l'étape suivante reste toujours visible. -->
        <footer class="panneau__pied"><ng-content select="[panneauPied]" /></footer>
      </div>
    </dialog>
  `,
  styles: `
    .panneau {
      position: fixed;
      inset: 0 0 0 auto;
      width: min(48rem, 100vw);
      max-width: none;
      height: 100dvh;
      max-height: none;
      margin: 0;
      padding: 0;
      overflow: hidden;
      border: 0;
      border-left: 1px solid var(--trait);
      background: var(--surface);
      color: var(--texte);
      box-shadow: var(--ombre-flottante);
    }
    .panneau[open] { animation: panneau-entree 220ms ease-out; }
    .panneau::backdrop {
      background: color-mix(in srgb, var(--encre) 35%, transparent);
      backdrop-filter: blur(2px);
    }
    @keyframes panneau-entree { from { transform: translateX(2rem); opacity: 0; } }
    @media (prefers-reduced-motion: reduce) { .panneau[open] { animation: none; } }

    .panneau__cadre {
      display: flex;
      flex-direction: column;
      height: 100%;
      border-top: 6px solid var(--couleur-fiche, var(--amethyste));
    }

    .panneau__entete {
      display: flex;
      align-items: center;
      gap: var(--e4);
      padding: var(--e5) var(--e5) var(--e4);
    }
    .panneau__drapeau {
      flex: none;
      width: 3rem;
      height: auto;
      border-radius: 6px;
      box-shadow: 0 0 0 1px var(--trait);
    }
    .panneau__initiales {
      display: grid;
      place-items: center;
      flex: none;
      width: 3.5rem;
      height: 3.5rem;
      border-radius: 50%;
      background: var(--degrade-marque);
      color: var(--blanc);
      font-size: 1.3rem;
      font-weight: 700;
      letter-spacing: 0.02em;
    }
    .panneau__titres { flex: 1; min-width: 0; }
    .panneau__titre {
      font-size: var(--taille-xl);
      color: var(--encre);
      overflow-wrap: anywhere;
    }
    .panneau__badge {
      margin-left: var(--e1);
      padding: 1px var(--e2);
      border-radius: 6px;
      vertical-align: middle;
      background: var(--couleur-fiche, var(--amethyste));
      color: #fff;
      font-size: var(--taille-s);
      font-weight: 700;
      letter-spacing: 0.05em;
    }
    .panneau__sous-titre { margin-top: 2px; color: var(--texte-doux); }
    .panneau__actions { display: flex; align-items: center; gap: var(--e2); flex: none; }
    .panneau__fermer {
      display: grid;
      place-items: center;
      width: 2.5rem;
      height: 2.5rem;
      border: 0;
      border-radius: 50%;
      background: transparent;
      color: var(--texte-doux);
      cursor: pointer;
    }
    .panneau__fermer:hover { background: var(--lavande); color: var(--encre); }
    .panneau__fermer:focus-visible { outline: none; box-shadow: var(--focus); }

    .panneau__onglets {
      position: relative;
      flex: none;
      overflow-x: auto;
      padding: 0 var(--e5);
      border-bottom: 1.5px solid var(--trait);
      scrollbar-width: thin;
    }
    .panneau__onglets ul { display: flex; gap: var(--e1); margin: 0; padding: 0; list-style: none; }
    .panneau__onglet {
      position: relative;
      display: flex;
      align-items: center;
      gap: var(--e2);
      padding: var(--e3) var(--e3);
      border: 0;
      border-radius: var(--rayon-controle) var(--rayon-controle) 0 0;
      background: none;
      font: inherit;
      font-weight: 600;
      color: var(--texte-doux);
      white-space: nowrap;
      cursor: pointer;
      transition: background-color var(--duree), color var(--duree);
    }
    .panneau__onglet:hover:not(:disabled) { background: var(--lavande); color: var(--encre); }
    .panneau__onglet:focus-visible { outline: none; box-shadow: inset var(--focus); }
    /* L'onglet actif est souligné d'un trait épais qui recouvre la bordure du bandeau. */
    .panneau__onglet::after {
      content: '';
      position: absolute;
      left: var(--e2);
      right: var(--e2);
      bottom: -1.5px;
      height: 3px;
      border-radius: 3px 3px 0 0;
      background: transparent;
    }
    .panneau__onglet--actif { color: var(--encre); }
    .panneau__onglet--actif::after { background: var(--couleur-fiche, var(--amethyste)); }
    .panneau__onglet--actif shwo-icone { color: var(--couleur-fiche, var(--amethyste)); }
    .panneau__onglet:disabled { cursor: not-allowed; opacity: 0.55; }
    .panneau__compteur {
      min-width: 1.4rem;
      padding: 0 6px;
      border-radius: 999px;
      background: var(--lavande);
      color: var(--amethyste-fonce);
      font-size: var(--taille-xs);
      text-align: center;
      line-height: 1.3rem;
    }
    .panneau__alerte { width: 8px; height: 8px; border-radius: 50%; background: var(--rouge); }
    .panneau__bientot {
      padding: 1px var(--e2);
      border-radius: 999px;
      background: var(--lavande);
      font-size: var(--taille-xs);
    }

    .panneau__contenu {
      flex: 1;
      min-height: 0;
      overflow-y: auto;
      padding: var(--e5) var(--e5) var(--e7);
    }

    @media (max-width: 600px) {
      .panneau__entete { flex-wrap: wrap; padding: var(--e4) var(--e4) var(--e3); }
      .panneau__drapeau, .panneau__initiales { order: -2; }
      .panneau__titres { flex-basis: 100%; }
      .panneau__actions { order: -1; margin-left: auto; }
      .panneau__initiales { width: 3rem; height: 3rem; font-size: 1.1rem; }
      .panneau__onglets { padding: 0 var(--e3); }
      .panneau__contenu { padding: var(--e4) var(--e4) var(--e6); }
    }
  `,
})
export class PanneauFiche {
  readonly titre = input.required<string>();
  readonly sousTitre = input<string>();
  /** Affichées quand il n'y a pas de drapeau. */
  readonly initiales = input('');
  /** Le code pays d'un drapeau (fiche d'une langue) : remplace les initiales. */
  readonly drapeau = input<string | null>(null);
  /** Une étiquette à côté du titre (ex. le code « DE » d'une langue). */
  readonly badge = input<string | null>(null);
  /** La couleur du liseré et de l'onglet actif ; par défaut, le violet de Shwo. */
  readonly couleur = input<string | null>(null);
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

  /** Un clic sur le voile, à côté du volet, arrive sur la boîte elle-même : on ferme. */
  protected clic(evenement: MouseEvent): void {
    if (evenement.target === this.boite().nativeElement) {
      this.boite().nativeElement.close();
    }
  }
}
