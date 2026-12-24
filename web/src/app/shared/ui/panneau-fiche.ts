import {
  ChangeDetectionStrategy, Component, ElementRef, afterNextRender, inject, input, model, output, viewChild,
} from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import type { IconNode } from 'lucide';
import { X } from 'lucide';
import type { SujetPhoto } from '../../core/api/photos-api';
import { PiedPanneau } from './actions-panneau';
import { Icone } from './icone';
import { PhotoFiche } from './photo-fiche';
import { AlerteSaisie, SaisieEnCours } from './saisie-en-cours';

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
 * Une fiche (apprenant, membre du personnel, langue…) ou un formulaire : un volet qui glisse depuis la droite,
 * par-dessus l'application qui reste visible à gauche, estompée.
 *   <shwo-panneau-fiche titre="Aïcha Mbarga" sousTitre="Apprenante, site Akwa" initiales="AM"
 *                       [onglets]="onglets" [(onglet)]="onglet" (fermer)="…">
 *     <button panneauAction …>Modifier</button>
 *     … le contenu de l'onglet actif …
 *   </shwo-panneau-fiche>
 * En-tête (photo, drapeau ou initiales, nom, description, actions, croix), onglets à la verticale s'il y en a, le contenu, puis le pied.
 * En haut à droite, ce qu'on peut faire de la fiche (panneauAction : « Modifier »). En bas à droite, toujours visible,
 * ce qui confirme le formulaire ou l'étape affichés (shwoActionsPanneau : « Annuler », « Enregistrer »).
 * C'est une boîte modale native : le focus y reste, et la fiche se ferme par la croix, Échap ou un clic à côté.
 * Si un formulaire marqué shwoSaisie a été modifié, une alerte demande d'abord s'il faut abandonner ou continuer.
 */
@Component({
  selector: 'shwo-panneau-fiche',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [AlerteSaisie, Icone, NgTemplateOutlet, PhotoFiche],
  providers: [SaisieEnCours, PiedPanneau],
  template: `
    <dialog #boite class="panneau" [class.panneau--large]="onglets().length > 0" aria-labelledby="panneau-titre" (cancel)="echap($event)"
            (close)="fermee($event)" (click)="clic($event)">
      <div class="panneau__cadre" [style.--couleur-fiche]="couleur()">
        <header class="panneau__entete">
          @if (photo(); as p) {
            <shwo-photo-fiche [sujet]="p.sujet" [id]="p.id" [version]="p.version" taille="3.5rem">
              <ng-container [ngTemplateOutlet]="sansPhoto" />
            </shwo-photo-fiche>
          } @else {
            <ng-container [ngTemplateOutlet]="sansPhoto" />
          }
          <ng-template #sansPhoto>
            @if (drapeau(); as d) {
              <img class="panneau__drapeau" [src]="'drapeaux/' + d + '.svg'" alt="" width="48" height="36" />
            } @else {
              <span class="panneau__initiales" aria-hidden="true">{{ initiales() }}</span>
            }
          </ng-template>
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
            <button type="button" class="panneau__fermer" aria-label="Fermer" (click)="quitter()">
              <shwo-icone [icone]="iconeFermer" taille="1.25em" />
            </button>
          </div>
        </header>

        <div class="panneau__corps">
          @if (onglets().length > 0) {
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
                      (click)="changerDOnglet(o.cle)"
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
          }

          <section class="panneau__contenu">
            <ng-content />
          </section>
        </div>

        @if (pied.actions(); as actions) {
          <footer class="panneau__pied">
            <ng-container [ngTemplateOutlet]="actions" />
          </footer>
        }
      </div>
      <shwo-alerte-saisie />
    </dialog>
  `,
  styles: `
    .panneau {
      position: fixed;
      inset: 0 0 0 auto;
      width: min(44rem, 100vw);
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
    .panneau--large { width: min(62rem, 100vw); }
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
    }

    .panneau__entete {
      display: flex;
      align-items: center;
      gap: var(--e4);
      padding: var(--e4) var(--e5);
      border-bottom: 1px solid var(--trait);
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
      width: 3rem;
      height: 3rem;
      border-radius: var(--bulle);
      background: var(--degrade-marque);
      color: var(--blanc);
      font-size: 1.05rem;
      font-weight: var(--graisse-initiales);
    }
    .panneau__titres { flex: 1; min-width: 0; }
    .panneau__titre {
      font-size: var(--taille-xl);
      font-weight: 550;
      letter-spacing: -0.02em;
      color: var(--encre);
      overflow-wrap: anywhere;
    }
    .panneau__badge {
      margin-left: var(--e1);
      padding: 1px var(--e2);
      border-radius: 6px;
      vertical-align: middle;
      background: var(--lavande);
      color: var(--texte-doux);
      font-size: var(--taille-xs);
      font-weight: 600;
      letter-spacing: 0;
    }
    .panneau__sous-titre { margin-top: 2px; font-size: var(--taille-s); color: var(--texte-doux); }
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

    /* Les onglets à gauche, le contenu à droite ; en bande au-dessus sur un écran étroit (styles/_panneaux.scss). */
    .panneau__corps {
      display: grid;
      flex: 1;
      grid-template: minmax(0, 1fr) / minmax(0, 1fr);
      min-height: 0;
    }
    .panneau--large .panneau__corps { grid-template-columns: 14rem minmax(0, 1fr); }

    .panneau__contenu {
      min-height: 0;
      overflow-y: auto;
      padding: var(--e5) var(--e5) var(--e7);
    }

    .panneau__pied {
      display: flex;
      flex: none;
      flex-wrap: wrap;
      justify-content: flex-end;
      gap: var(--e2);
      padding: var(--e3) var(--e5) max(var(--e3), env(safe-area-inset-bottom));
      border-top: 1px solid var(--trait);
      background: var(--surface);
    }

    @media (max-width: 760px) {
      .panneau--large .panneau__corps { grid-template: auto minmax(0, 1fr) / minmax(0, 1fr); }
    }
    @media (max-width: 600px) {
      .panneau__entete { flex-wrap: wrap; gap: var(--e3) var(--e2); padding: var(--e4) var(--e4) var(--e3); }
      /* Avec « Modifier », les actions passent au-dessus du titre ; la croix seule reste à côté. */
      .panneau__actions:has(> :not(.panneau__fermer)) { order: -1; flex: 1 1 100%; justify-content: flex-end; gap: var(--e1); }
      .panneau__initiales { width: 2.75rem; height: 2.75rem; font-size: 1rem; }
      .panneau__contenu { padding: var(--e4) var(--e4) var(--e6); }
      .panneau__pied { padding-inline: var(--e4); }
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
  /** La photo de la fiche : si elle en a une, elle remplace le drapeau et les initiales. */
  readonly photo = input<{ sujet: SujetPhoto; id: string; version?: string | null } | null>(null);
  /** Une étiquette à côté du titre (ex. le code « DE » d'une langue). */
  readonly badge = input<string | null>(null);
  /** La couleur de l'onglet actif ; par défaut, le violet de Shwo. */
  readonly couleur = input<string | null>(null);
  /** Vide pour un simple formulaire : pas d'onglets. */
  readonly onglets = input<OngletFiche[]>([]);
  /** La clé de l'onglet affiché ; lié dans les deux sens : [(onglet)]. */
  readonly onglet = model('');
  /** La croix, Échap ou un clic à côté du panneau. */
  readonly fermer = output<void>();

  protected readonly iconeFermer = X;
  protected readonly pied = inject(PiedPanneau);
  private readonly saisie = inject(SaisieEnCours);
  private readonly boite = viewChild.required<ElementRef<HTMLDialogElement>>('boite');

  /** Vrai quand la fermeture a été acceptée : la saisie, s'il y en avait une, est abandonnée. */
  private fermetureVoulue = false;

  constructor() {
    afterNextRender(() => this.boite().nativeElement.showModal());
  }

  /** La croix, Échap et le clic à côté passent tous par ici : rien ne se perd sans qu'on l'ait demandé. */
  protected quitter(): void {
    this.saisie.quitter(() => {
      this.fermetureVoulue = true;
      this.boite().nativeElement.close();
    });
  }

  /** Un clic sur le voile, à côté du volet, arrive sur la boîte elle-même. */
  protected clic(evenement: MouseEvent): void {
    if (evenement.target === this.boite().nativeElement) {
      this.quitter();
    }
  }

  protected echap(evenement: Event): void {
    if (evenement.target === this.boite().nativeElement) {
      evenement.preventDefault();
      this.quitter();
    }
  }

  protected fermee(evenement: Event): void {
    const boite = this.boite().nativeElement;
    if (evenement.target !== boite) {
      return;
    }
    // Après deux Échap de suite, le navigateur ferme sans demander l'avis de la page : on rouvre et on pose la question.
    if (!this.fermetureVoulue && this.saisie.modifiee()) {
      boite.showModal();
      this.quitter();
      return;
    }
    this.fermer.emit();
  }

  /** Changer d'onglet retire le formulaire affiché : même question qu'à la fermeture. */
  protected changerDOnglet(cle: string): void {
    if (cle !== this.onglet()) {
      this.saisie.quitter(() => this.onglet.set(cle));
    }
  }
}
