import { ChangeDetectionStrategy, Component, computed, input, signal } from '@angular/core';
import { part } from './echelles';

/** Une part de l'anneau. La couleur suit la chose (un mode de paiement, une langue), jamais son rang. */
export interface PartAnneau {
  cle: string;
  libelle: string;
  valeur: number;
  /** Une couleur CSS : une variable (var(--serie-especes)) ou la couleur d'une langue. */
  couleur: string;
}

const TAILLE = 176;
const EPAISSEUR = 22;
const RAYON = (TAILLE - EPAISSEUR) / 2 - 3;
const CIRCONFERENCE = 2 * Math.PI * RAYON;
/** L'espace couleur du fond entre deux parts : il sépare sans trait de contour. */
const ECART = 2;

/**
 * Un tout partagé en quelques parts (au plus six), en anneau, avec sa légende chiffrée.
 * Le centre donne le total ; au survol ou au focus d'une part, il donne cette part.
 * La légende porte toujours les noms, montants et pourcentages : la couleur n'est jamais la seule information.
 */
@Component({
  selector: 'shwo-anneau',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="anneau">
      <div class="anneau__dessin" [style.width.px]="taille" [style.height.px]="taille">
        <svg [attr.width]="taille" [attr.height]="taille" [attr.viewBox]="'0 0 ' + taille + ' ' + taille" aria-hidden="true">
          <circle class="anneau__piste" [attr.cx]="taille / 2" [attr.cy]="taille / 2" [attr.r]="rayon" [attr.stroke-width]="epaisseur" />
          @for (s of segments(); track s.cle) {
            <circle class="anneau__part" [class.anneau__part--eteinte]="actif() !== null && actif() !== s.cle"
                    [attr.cx]="taille / 2" [attr.cy]="taille / 2" [attr.r]="rayon"
                    [attr.stroke]="s.couleur" [attr.stroke-width]="actif() === s.cle ? epaisseur + 6 : epaisseur"
                    [attr.stroke-dasharray]="s.trait + ' ' + circonference" [attr.stroke-dashoffset]="s.decalage"
                    (pointerenter)="actif.set(s.cle)" (pointerleave)="actif.set(null)" />
          }
        </svg>
        <div class="anneau__centre" aria-hidden="true">
          @if (centre(); as c) {
            <strong>{{ c.valeur }}</strong>
            <span>{{ c.libelle }}</span>
          }
        </div>
      </div>

      @if (total() > 0) {
        <ul class="anneau__legende" [attr.aria-label]="titre()">
          @for (p of lignes(); track p.cle) {
            <li class="anneau__ligne" [class.anneau__ligne--active]="actif() === p.cle" tabindex="0"
                (pointerenter)="actif.set(p.cle)" (pointerleave)="actif.set(null)"
                (focus)="actif.set(p.cle)" (blur)="actif.set(null)">
              <span class="anneau__pastille" [style.background]="p.couleur" aria-hidden="true"></span>
              <span class="anneau__nom">{{ p.libelle }}</span>
              <span class="anneau__valeur">{{ formater()(p.valeur) }}</span>
              <span class="anneau__part-pourcent">{{ p.pourcent }} %</span>
            </li>
          }
        </ul>
      } @else {
        <p class="anneau__vide">{{ messageVide() }}</p>
      }
    </div>
  `,
  styles: `
    :host { display: block; }
    .anneau { display: flex; flex-wrap: wrap; align-items: center; justify-content: center; gap: var(--e4) var(--e6); }
    .anneau__dessin { position: relative; flex: none; }
    svg { display: block; transform: rotate(-90deg); overflow: visible; }
    .anneau__piste { fill: none; stroke: var(--lavande); }
    .anneau__part { fill: none; transition: stroke-width var(--duree), opacity var(--duree); cursor: pointer; }
    .anneau__part--eteinte { opacity: 0.35; }
    .anneau__centre {
      position: absolute; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center;
      gap: 2px; padding: 0 2.2rem; text-align: center; pointer-events: none;
    }
    .anneau__centre strong { font-size: var(--taille-l); font-weight: 700; color: var(--encre); letter-spacing: -0.01em; line-height: 1.15; }
    .anneau__centre span { font-size: var(--taille-xs); color: var(--texte-doux); line-height: 1.3; }

    .anneau__legende { flex: 1 1 13rem; display: flex; flex-direction: column; gap: 2px; margin: 0; padding: 0; list-style: none; }
    .anneau__ligne {
      display: grid; grid-template-columns: auto 1fr auto auto; align-items: center; gap: var(--e3);
      padding: var(--e2) var(--e3); border-radius: var(--rayon-controle); font-size: var(--taille-s);
      transition: background var(--duree);
    }
    .anneau__ligne--active { background: var(--lavande); }
    .anneau__ligne:focus-visible { outline: none; box-shadow: var(--focus); }
    .anneau__pastille { width: 0.75rem; height: 0.75rem; border-radius: 3px; }
    .anneau__nom { color: var(--texte); font-weight: 550; min-width: 0; overflow-wrap: anywhere; }
    .anneau__valeur { color: var(--encre); font-weight: 650; font-variant-numeric: tabular-nums; white-space: nowrap; }
    .anneau__part-pourcent { min-width: 3.2em; text-align: right; color: var(--texte-doux); font-variant-numeric: tabular-nums; }
    .anneau__vide { flex: 1 1 13rem; color: var(--texte-doux); font-size: var(--taille-s); }
  `,
})
export class Anneau {
  readonly parts = input.required<PartAnneau[]>();
  /** Le nom de l'ensemble, pour le lecteur d'écran : « Encaissements par mode de paiement ». */
  readonly titre = input.required<string>();
  /** Sous le total, au centre : « encaissés ». */
  readonly libelleTotal = input('au total');
  readonly formater = input<(valeur: number) => string>((v) => String(v));
  readonly messageVide = input('Rien sur cette période.');

  protected readonly taille = TAILLE;
  protected readonly epaisseur = EPAISSEUR;
  protected readonly rayon = RAYON;
  protected readonly circonference = CIRCONFERENCE;
  protected readonly actif = signal<string | null>(null);

  protected readonly total = computed(() => this.parts().reduce((somme, p) => somme + p.valeur, 0));

  protected readonly lignes = computed(() =>
    this.parts().map((p) => ({ ...p, pourcent: part(p.valeur, this.total()) })),
  );

  /** Chaque part est un arc du même cercle, décalé de la longueur des précédentes. */
  protected readonly segments = computed(() => {
    const total = this.total();
    if (total === 0) {
      return [];
    }
    const visibles = this.parts().filter((p) => p.valeur > 0);
    const ecart = visibles.length > 1 ? ECART : 0;
    let parcouru = 0;
    return visibles.map((p) => {
      const longueur = (p.valeur / total) * CIRCONFERENCE;
      const segment = { cle: p.cle, couleur: p.couleur, trait: Math.max(longueur - ecart, 0.5), decalage: -parcouru };
      parcouru += longueur;
      return segment;
    });
  });

  protected readonly centre = computed(() => {
    const cle = this.actif();
    const choisie = cle ? this.lignes().find((p) => p.cle === cle) : undefined;
    if (choisie) {
      return { valeur: this.formater()(choisie.valeur), libelle: `${choisie.libelle} · ${choisie.pourcent} %` };
    }
    return { valeur: this.formater()(this.total()), libelle: this.libelleTotal() };
  });
}
