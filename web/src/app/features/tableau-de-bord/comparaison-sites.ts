import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { TableauDeBord } from '../../core/modeles';
import { Montant } from '../../shared/ui/montant';

type BilanSite = NonNullable<TableauDeBord['parSite']>[number];

/**
 * Les sites côte à côte, pour le directeur : une barre par site (apprenants actifs), le chiffre au bout,
 * l'encaissé de la période. Le site affiché en haut de l'écran ressort ; les autres servent de comparaison.
 */
@Component({
  selector: 'shwo-comparaison-sites',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Montant],
  template: `
    <ul class="sites">
      @for (s of lignes(); track s.siteId) {
        <li class="site" [class.site--courant]="s.courant">
          <span class="nom">{{ s.nom }}</span>
          <span class="barre" aria-hidden="true"><span [style.width.%]="s.largeur"></span></span>
          <span class="apprenants">{{ s.apprenantsActifs }} <small>{{ s.apprenantsActifs > 1 ? 'apprenants' : 'apprenant' }}</small></span>
          <span class="recettes"><shwo-montant [valeur]="s.recettes" /></span>
        </li>
      }
    </ul>
  `,
  styles: `
    .sites { display: flex; flex-direction: column; gap: var(--e1); margin: 0; padding: 0; list-style: none; }
    .site {
      display: grid; grid-template-columns: minmax(5rem, 8rem) minmax(4rem, 1fr) auto auto; align-items: center;
      gap: var(--e4); padding: var(--e3); border-radius: var(--rayon-controle); font-size: var(--taille-s);
    }
    .site--courant { background: var(--lavande); }
    .nom { font-weight: 600; color: var(--texte); overflow-wrap: anywhere; }
    .site--courant .nom { font-weight: 700; color: var(--encre); }
    .barre { display: block; height: 10px; border-radius: 999px; background: color-mix(in srgb, var(--amethyste) 10%, var(--surface)); }
    .barre span { display: block; height: 100%; border-radius: 999px; background: color-mix(in srgb, var(--amethyste) 45%, var(--surface)); }
    .site--courant .barre span { background: var(--amethyste); }
    .apprenants { min-width: 7.5rem; text-align: right; font-weight: 700; color: var(--encre); font-variant-numeric: tabular-nums; white-space: nowrap; }
    .apprenants small { font-weight: 500; color: var(--texte-doux); }
    .recettes { min-width: 7.5rem; text-align: right; }
    @media (max-width: 600px) {
      .site { grid-template-columns: minmax(0, 1fr) auto; gap: var(--e2) var(--e3); }
      .barre { grid-column: 1 / -1; grid-row: 2; }
      .apprenants { min-width: 0; }
      .recettes { grid-column: 1 / -1; grid-row: 3; min-width: 0; text-align: left; }
    }
  `,
})
export class ComparaisonSites {
  readonly sites = input.required<BilanSite[]>();
  /** Le site affiché en haut de l'écran. */
  readonly siteCourant = input<string | null>(null);

  protected readonly lignes = computed(() => {
    const maximum = Math.max(1, ...this.sites().map((s) => s.apprenantsActifs));
    return this.sites().map((s) => ({
      ...s,
      courant: s.siteId === this.siteCourant(),
      // Un site avec des apprenants garde une barre visible, même petite.
      largeur: s.apprenantsActifs > 0 ? Math.max(2, (s.apprenantsActifs / maximum) * 100) : 0,
    }));
  });
}
