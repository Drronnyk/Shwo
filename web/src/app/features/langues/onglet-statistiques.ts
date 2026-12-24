import { ChangeDetectionStrategy, Component, computed, inject, input, resource } from '@angular/core';
import { LanguesApi } from '../../core/api/langues-api';
import { Langue } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Chargement } from '../../shared/ui/chargement';
import { Montant } from '../../shared/ui/montant';

/**
 * L'onglet Statistiques : inscrits en cours et encaissements, par niveau puis par site.
 * Une seule série, dans la couleur de la langue : des barres fines, la valeur écrite à côté en encre,
 * les six niveaux toujours présents pour comparer d'un coup d'œil. Les chiffres restent lisibles sans les barres.
 */
@Component({
  selector: 'shwo-onglet-statistiques',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, Montant],
  template: `
    @if (stats.error()) {
      <p class="etat etat--erreur" role="alert">Impossible de charger les statistiques.</p>
    } @else if (stats.hasValue()) {
      @let s = stats.value();
      <ul class="chiffres">
        <li>
          <span class="chiffres__libelle">Inscrits en cours</span>
          <span class="chiffres__valeur">{{ s.total.inscrits }}</span>
        </li>
        <li>
          <span class="chiffres__libelle">Encaissé</span>
          <shwo-montant [valeur]="s.total.encaisse" taille="grand" />
        </li>
      </ul>

      <h3 class="rubrique__titre stats__titre">Par niveau{{ siteId() ? ', ' + referentiel.nomSite(siteId()!) : '' }}</h3>
      <table class="barres" [style.--couleur-langue]="langue().couleur">
        <caption class="visuellement-cache">Inscrits en cours et encaissé, par niveau</caption>
        <thead class="visuellement-cache">
          <tr><th scope="col">Niveau</th><th scope="col">Inscrits</th><th scope="col">Encaissé</th></tr>
        </thead>
        <tbody>
          @for (n of s.parNiveau; track n.niveau) {
            <tr [title]="n.niveau + ' : ' + n.inscrits + ' inscrit' + (n.inscrits > 1 ? 's' : '')">
              <th scope="row" class="barres__libelle">{{ n.niveau }}</th>
              <td class="barres__piste">
                <span class="barres__barre" [style.width.%]="largeur(n.inscrits)"></span>
                <span class="barres__valeur">{{ n.inscrits }}</span>
              </td>
              <td class="barres__montant"><shwo-montant [valeur]="n.encaisse" /></td>
            </tr>
          }
        </tbody>
      </table>

      @if (s.parSite.length > 1) {
        <h3 class="rubrique__titre stats__titre">Par site</h3>
        <table class="tableau">
          <thead>
            <tr><th scope="col">Site</th><th scope="col" class="nombre">Inscrits en cours</th><th scope="col" class="nombre">Encaissé</th></tr>
          </thead>
          <tbody>
            @for (p of s.parSite; track p.siteId) {
              <tr>
                <td>{{ referentiel.nomSite(p.siteId) }}</td>
                <td class="nombre">{{ p.inscrits }}</td>
                <td class="nombre"><shwo-montant [valeur]="p.encaisse" /></td>
              </tr>
            }
          </tbody>
        </table>
      }
    } @else {
      <shwo-chargement libelle="Chargement des statistiques…" />
    }
  `,
  styles: `
    .stats__titre { margin: var(--e5) 0 var(--e2); }
    .barres { width: 100%; border-collapse: collapse; }
    .barres tr:hover { background: var(--brume); }
    .barres th, .barres td { padding: var(--e2) var(--e2); }
    .barres__libelle { width: 3rem; font-weight: 600; color: var(--encre); text-align: left; }
    .barres__piste { display: flex; align-items: center; gap: var(--e2); }
    .barres__barre { display: block; height: 10px; min-width: 2px; border-radius: 0 4px 4px 0; background: var(--couleur-langue); }
    .barres__valeur { font-weight: 600; color: var(--encre); font-variant-numeric: tabular-nums; }
    .barres__montant { width: 9rem; text-align: right; }
  `,
})
export class OngletStatistiques {
  readonly langue = input.required<Langue>();
  /** Null : tous les sites. */
  readonly siteId = input<string | null>(null);

  private readonly api = inject(LanguesApi);
  protected readonly referentiel = inject(Referentiel);

  protected readonly stats = resource({
    params: () => ({ id: this.langue().id, siteId: this.siteId() }),
    loader: ({ params }) => this.api.statistiques(params.id, params.siteId),
  });

  private readonly maximum = computed(() =>
    Math.max(1, ...(this.stats.hasValue() ? this.stats.value().parNiveau.map((n) => n.inscrits) : [0])),
  );

  /** La barre la plus longue occupe 85 % de la piste : la valeur garde sa place à droite. */
  protected largeur(inscrits: number): number {
    return (inscrits / this.maximum()) * 85;
  }
}
