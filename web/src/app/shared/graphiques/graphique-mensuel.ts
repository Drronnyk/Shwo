import {
  ChangeDetectionStrategy, Component, DestroyRef, ElementRef, afterNextRender, computed, inject, input, signal,
} from '@angular/core';
import { compacter, graduations } from './echelles';

/** Un mois du graphique. */
export interface PointMensuel {
  /** « janv. » : sous l'axe. */
  libelle: string;
  /** « janvier 2027 » : dans l'infobulle et le tableau. */
  titre: string;
  valeur: number;
  /** Le mois fait partie de la période regardée : il est mis en avant, les autres servent de contexte. */
  enPeriode: boolean;
}

const HAUTEUR = 220;
const MARGE = { haut: 22, droite: 14, bas: 26, gauche: 46 };
const LARGEUR_COLONNE_MAX = 24;
const RAYON = 4;

/**
 * Douze mois d'une seule mesure, en courbe (des montants qui évoluent) ou en colonnes (des effectifs qui s'additionnent).
 * Une seule série : pas de légende, le titre de la carte dit ce qui est tracé.
 * Le survol (ou les flèches du clavier) montre la valeur d'un mois ; le tableau sous le graphique les donne toutes.
 */
@Component({
  selector: 'shwo-graphique-mensuel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="graphique" [style.height.px]="hauteur">
      @if (largeur() > 0) {
        <svg [attr.width]="largeur()" [attr.height]="hauteur" role="img" [attr.aria-label]="resume()" tabindex="0"
             (keydown)="clavier($event)" (blur)="actif.set(null)">
          <!-- Les graduations : un trait fin, discret, et leurs valeurs à gauche. -->
          @for (g of axe(); track g.valeur) {
            <line class="graphique__grille" [attr.x1]="marge.gauche" [attr.x2]="largeur() - marge.droite"
                  [attr.y1]="g.y" [attr.y2]="g.y" />
            <text class="graphique__graduation" [attr.x]="marge.gauche - 8" [attr.y]="g.y" dy="0.32em" text-anchor="end">
              {{ g.texte }}
            </text>
          }
          @for (p of positions(); track p.titre; let i = $index) {
            @if (p.libelleVisible) {
              <text class="graphique__mois" [class.graphique__mois--periode]="p.enPeriode"
                    [attr.x]="p.x" [attr.y]="hauteur - 6" text-anchor="middle">{{ p.libelle }}</text>
            }
          }

          @if (forme() === 'courbe') {
            <path class="graphique__aire" [attr.d]="aire()" />
            <path class="graphique__ligne" [attr.d]="ligne()" />
            @if (actif() !== null) {
              <line class="graphique__repere" [attr.x1]="positions()[actif()!].x" [attr.x2]="positions()[actif()!].x"
                    [attr.y1]="marge.haut - 6" [attr.y2]="hauteur - marge.bas" />
            }
            @if (pointFinal(); as f) {
              <circle class="graphique__point" [attr.cx]="f.x" [attr.cy]="f.y" r="5" />
              <text class="graphique__valeur" [attr.x]="f.x" [attr.y]="f.y - 12" text-anchor="end">{{ formater()(f.valeur) }}</text>
            }
            @if (actif() !== null && actif() !== positions().length - 1) {
              <circle class="graphique__point" [attr.cx]="positions()[actif()!].x" [attr.cy]="positions()[actif()!].y" r="5" />
            }
          } @else {
            @for (p of positions(); track p.titre; let i = $index) {
              <path class="graphique__colonne" [class.graphique__colonne--contexte]="!p.enPeriode"
                    [class.graphique__colonne--active]="actif() === i" [attr.d]="colonne(p)" />
            }
          }

          <!-- La zone de survol couvre tout le tracé : on vise un mois, pas un trait de 2 pixels. -->
          <rect class="graphique__survol" [attr.x]="marge.gauche" [attr.y]="0"
                [attr.width]="largeur() - marge.gauche - marge.droite" [attr.height]="hauteur - marge.bas"
                (pointermove)="survoler($event)" (pointerleave)="actif.set(null)" />
        </svg>

        @if (bulle(); as b) {
          <div class="graphique__bulle" role="status" [style.left.px]="b.x" [style.top.px]="b.y"
               [class.graphique__bulle--gauche]="b.aGauche">
            <strong>{{ b.valeur }}</strong>
            <span>{{ b.titre }}</span>
          </div>
        }
      }
    </div>

    <details class="graphique__donnees">
      <summary>Voir les chiffres</summary>
      <table class="tableau">
        <caption class="visuellement-cache">{{ titre() }}, mois par mois</caption>
        <thead>
          <tr><th scope="col">Mois</th><th scope="col" class="nombre">{{ titre() }}</th></tr>
        </thead>
        <tbody>
          @for (p of points(); track p.titre) {
            <tr><th scope="row">{{ p.titre }}</th><td class="nombre">{{ formater()(p.valeur) }}</td></tr>
          }
        </tbody>
      </table>
    </details>
  `,
  styles: `
    :host { display: block; --couleur-serie: var(--amethyste); }
    .graphique { position: relative; width: 100%; }
    svg { display: block; overflow: visible; border-radius: 6px; }
    svg:focus-visible { outline: none; box-shadow: var(--focus); }
    .graphique__grille { stroke: var(--trait); stroke-width: 1; }
    .graphique__graduation, .graphique__mois {
      font-size: 0.72rem; fill: var(--texte-doux); font-variant-numeric: tabular-nums;
    }
    .graphique__mois--periode { fill: var(--texte); font-weight: 650; }
    .graphique__ligne { fill: none; stroke: var(--couleur-serie); stroke-width: 2; stroke-linejoin: round; stroke-linecap: round; }
    .graphique__aire { fill: var(--couleur-serie); opacity: 0.1; }
    .graphique__repere { stroke: var(--texte-doux); stroke-width: 1; }
    .graphique__point { fill: var(--couleur-serie); stroke: var(--surface); stroke-width: 2; }
    .graphique__valeur { font-size: 0.78rem; font-weight: 700; fill: var(--encre); }
    .graphique__colonne { fill: var(--couleur-serie); transition: opacity var(--duree); }
    .graphique__colonne--contexte { fill: color-mix(in srgb, var(--couleur-serie) 30%, var(--surface)); }
    .graphique__colonne--active { opacity: 0.8; }
    .graphique__survol { fill: transparent; cursor: crosshair; }

    .graphique__bulle {
      position: absolute; z-index: 2; transform: translate(12px, -50%);
      display: flex; flex-direction: column; gap: 2px; padding: var(--e2) var(--e3);
      border: 1px solid var(--trait); border-radius: var(--rayon-controle);
      background: var(--surface); box-shadow: var(--ombre-flottante);
      white-space: nowrap; pointer-events: none;
    }
    .graphique__bulle--gauche { transform: translate(calc(-100% - 12px), -50%); }
    .graphique__bulle strong { font-size: var(--taille-m); color: var(--encre); }
    .graphique__bulle span { font-size: var(--taille-xs); color: var(--texte-doux); }

    .graphique__donnees { margin-top: var(--e3); font-size: var(--taille-s); }
    .graphique__donnees summary {
      width: fit-content; cursor: pointer; color: var(--texte-doux); font-weight: 550;
    }
    .graphique__donnees summary:hover { color: var(--amethyste); }
    .graphique__donnees table { margin-top: var(--e2); }
  `,
})
export class GraphiqueMensuel {
  readonly points = input.required<PointMensuel[]>();
  readonly forme = input<'courbe' | 'colonnes'>('courbe');
  /** Ce qui est mesuré, pour le lecteur d'écran et le tableau : « Recettes (FCFA) ». */
  readonly titre = input.required<string>();
  /** La valeur telle qu'on la lit dans l'infobulle et le tableau. */
  readonly formater = input<(valeur: number) => string>((v) => String(v));

  protected readonly hauteur = HAUTEUR;
  protected readonly marge = MARGE;
  protected readonly largeur = signal(0);
  protected readonly actif = signal<number | null>(null);

  private readonly maximum = computed(() => Math.max(0, ...this.points().map((p) => p.valeur)));
  private readonly echelle = computed(() => graduations(this.maximum()));
  private readonly plafond = computed(() => this.echelle()[this.echelle().length - 1]);

  private y(valeur: number): number {
    const zone = HAUTEUR - MARGE.haut - MARGE.bas;
    return MARGE.haut + zone - (valeur / this.plafond()) * zone;
  }

  protected readonly axe = computed(() =>
    this.echelle().map((valeur) => ({ valeur, y: this.y(valeur), texte: compacter(valeur) })),
  );

  protected readonly positions = computed(() => {
    const points = this.points();
    const zone = this.largeur() - MARGE.gauche - MARGE.droite;
    const bande = zone / Math.max(points.length, 1);
    // Sur un écran étroit, un mois sur deux sous l'axe, en gardant toujours le dernier.
    const pas = bande < 34 ? 2 : 1;
    return points.map((p, i) => ({
      ...p,
      x: MARGE.gauche + bande * (i + 0.5),
      y: this.y(p.valeur),
      bande,
      libelleVisible: (points.length - 1 - i) % pas === 0,
    }));
  });

  protected readonly ligne = computed(() =>
    this.positions().map((p, i) => `${i === 0 ? 'M' : 'L'}${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(' '),
  );

  protected readonly aire = computed(() => {
    const p = this.positions();
    if (p.length === 0) {
      return '';
    }
    const base = HAUTEUR - MARGE.bas;
    return `${this.ligne()} L${p[p.length - 1].x.toFixed(1)},${base} L${p[0].x.toFixed(1)},${base} Z`;
  });

  protected readonly pointFinal = computed(() => this.positions().at(-1) ?? null);

  protected colonne(p: { x: number; y: number; bande: number }): string {
    const base = HAUTEUR - MARGE.bas;
    const hauteur = base - p.y;
    if (hauteur <= 0) {
      return '';
    }
    const largeur = Math.min(LARGEUR_COLONNE_MAX, p.bande * 0.6);
    const r = Math.min(RAYON, hauteur, largeur / 2);
    const g = p.x - largeur / 2;
    const d = p.x + largeur / 2;
    // Bout arrondi en haut, pied carré sur la ligne de base.
    return `M${g},${base} V${p.y + r} Q${g},${p.y} ${g + r},${p.y} H${d - r} Q${d},${p.y} ${d},${p.y + r} V${base} Z`;
  }

  protected readonly bulle = computed(() => {
    const index = this.actif();
    if (index === null) {
      return null;
    }
    const p = this.positions()[index];
    return {
      x: p.x,
      y: Math.max(28, Math.min(p.y, HAUTEUR - MARGE.bas - 20)),
      aGauche: p.x > this.largeur() * 0.6,
      valeur: this.formater()(p.valeur),
      titre: p.titre,
    };
  });

  protected readonly resume = computed(() => {
    const points = this.points();
    const dernier = points.at(-1);
    return dernier
      ? `${this.titre()} sur douze mois, de ${points[0].titre} à ${dernier.titre} : ${this.formater()(dernier.valeur)} le dernier mois. Flèches gauche et droite pour lire chaque mois.`
      : this.titre();
  });

  constructor() {
    const element = inject(ElementRef<HTMLElement>).nativeElement as HTMLElement;
    const destruction = inject(DestroyRef);
    afterNextRender(() => {
      const mesurer = () => this.largeur.set(Math.floor(element.getBoundingClientRect().width));
      mesurer();
      // Sans ResizeObserver (vieux navigateur, tests), le graphique garde sa première mesure.
      if (typeof ResizeObserver === 'undefined') {
        return;
      }
      const observateur = new ResizeObserver(mesurer);
      observateur.observe(element);
      destruction.onDestroy(() => observateur.disconnect());
    });
  }

  protected survoler(evenement: PointerEvent): void {
    const svg = (evenement.currentTarget as SVGElement).ownerSVGElement!;
    const x = evenement.clientX - svg.getBoundingClientRect().left;
    const positions = this.positions();
    if (positions.length === 0) {
      return;
    }
    const index = Math.round((x - MARGE.gauche) / positions[0].bande - 0.5);
    this.actif.set(Math.max(0, Math.min(positions.length - 1, index)));
  }

  protected clavier(evenement: KeyboardEvent): void {
    const dernier = this.points().length - 1;
    const actuel = this.actif() ?? dernier + 1;
    if (evenement.key === 'ArrowLeft') {
      this.actif.set(Math.max(0, actuel - 1));
    } else if (evenement.key === 'ArrowRight') {
      this.actif.set(Math.min(dernier, (this.actif() ?? -1) + 1));
    } else if (evenement.key === 'Escape') {
      this.actif.set(null);
    } else {
      return;
    }
    evenement.preventDefault();
  }
}
