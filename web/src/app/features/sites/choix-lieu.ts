import { ChangeDetectionStrategy, Component, computed, inject, input, output, resource } from '@angular/core';
import { Villes } from '../../core/villes';
import { PAYS } from '../../shared/format/indicatifs';
import { Champ } from '../../shared/ui/champ';
import { ChoixRecherche, OptionRecherche } from '../../shared/ui/choix-recherche';
import { Lieu, nomDuPays } from './localisation';

const drapeau = (iso: string): string => `drapeaux/${iso.toLowerCase()}.svg`;

/**
 * Où est un site : le pays, puis une ville de ce pays. Changer de pays vide la ville.
 *   <shwo-choix-lieu [lieu]="lieu()" [erreurVille]="…" (choisir)="lieu.set($event)" />
 * La liste s'arrête aux localités d'environ 1 000 habitants : une ville absente peut toujours s'écrire.
 */
@Component({
  selector: 'shwo-choix-lieu',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Champ, ChoixRecherche],
  template: `
    <shwo-champ libelle="Pays" pour="site-pays" [obligatoire]="true">
      <shwo-choix-recherche pour="site-pays" libelle="Pays" [options]="pays" [valeur]="nomPays()" [image]="image()"
                            (choisir)="changerPays($event.cle)" />
    </shwo-champ>
    <shwo-champ libelle="Ville" pour="site-ville" [obligatoire]="true" [erreur]="erreurVille()"
                [aide]="villes.error() ? 'La liste des villes ne se charge pas : écrivez le nom.' : undefined">
      <shwo-choix-recherche pour="site-ville" libelle="Ville" indication="Choisir la ville" [options]="options()" [valeur]="lieu().ville"
                            [libre]="true" [chargement]="villes.isLoading()" [enErreur]="!!erreurVille()"
                            (choisir)="prendreVille($event.cle)" (ecrire)="changerVille($event)" />
    </shwo-champ>
  `,
  styles: `
    :host { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(14rem, 100%), 1fr)); gap: var(--e3) var(--e4); align-items: start; }
  `,
})
export class ChoixLieu {
  readonly lieu = input.required<Lieu>();
  readonly erreurVille = input<string | null>(null);
  readonly choisir = output<Lieu>();

  private readonly service = inject(Villes);
  protected readonly pays: OptionRecherche[] = PAYS.map((p) => ({ cle: p.iso, nom: p.nom, image: drapeau(p.iso) }));
  protected readonly nomPays = computed(() => nomDuPays(this.lieu().pays));
  protected readonly image = computed(() => drapeau(this.lieu().pays));
  private readonly iso = computed(() => this.lieu().pays);
  protected readonly villes = resource({ params: () => this.iso(), loader: ({ params }) => this.service.duPays(params) });
  private readonly liste = computed(() => (this.villes.hasValue() ? this.villes.value() : []));
  protected readonly options = computed<OptionRecherche[]>(() =>
    this.liste().map((v, i) => ({ cle: `${i}`, nom: v.nom, detail: v.region })),
  );

  protected changerPays(pays: string): void {
    if (pays !== this.lieu().pays) {
      this.choisir.emit({ pays, ville: '' });
    }
  }

  protected prendreVille(cle: string): void {
    const { nom, latitude, longitude } = this.liste()[Number(cle)];
    this.choisir.emit({ pays: this.lieu().pays, ville: nom, centre: { latitude, longitude } });
  }

  protected changerVille(ville: string): void {
    this.choisir.emit({ pays: this.lieu().pays, ville });
  }
}
