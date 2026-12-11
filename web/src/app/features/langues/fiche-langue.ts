import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { BookOpen, Building2, ChartColumn, Coins, GraduationCap, Pencil } from 'lucide';
import { plageNiveaux, preparation } from '../../core/langues';
import { Langue } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { formaterFcfa } from '../../shared/format/fcfa';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { OngletEnseignants } from './onglet-enseignants';
import { OngletNiveaux } from './onglet-niveaux';
import { OngletSites } from './onglet-sites';
import { OngletStatistiques } from './onglet-statistiques';
import { OngletTarifs } from './onglet-tarifs';

type CleOnglet = 'niveaux' | 'prix' | 'sites' | 'enseignants' | 'statistiques';

/**
 * La fiche d'une langue, dans le volet qui glisse depuis la droite (le même que pour un apprenant) :
 * son drapeau, son nom et son code, puis cinq onglets — Niveaux, Prix, Sites autorisés, Enseignants, Statistiques.
 */
@Component({
  selector: 'shwo-fiche-langue',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Icone, OngletEnseignants, OngletNiveaux, OngletSites, OngletStatistiques, OngletTarifs, PanneauFiche],
  template: `
    @if (langue(); as l) {
      <shwo-panneau-fiche
        [titre]="l.nom"
        [badge]="l.code.toUpperCase()"
        [drapeau]="l.drapeau"
        [couleur]="l.couleur"
        [sousTitre]="sousTitre(l)"
        [onglets]="onglets()"
        [(onglet)]="onglet"
        (fermer)="fermer.emit()"
      >
        @if (peutModifier()) {
          <button panneauAction shwoBouton variante="secondaire" type="button" (click)="modifier.emit(l)">
            <shwo-icone [icone]="icones.modifier" taille="1.05em" />
            Modifier
          </button>
        }

        @if (l.description) {
          <p class="fiche-langue__description">{{ l.description }}</p>
        }

        @switch (onglet()) {
          @case ('niveaux') {
            <shwo-onglet-niveaux [langue]="l" [peutModifier]="peutModifier()" (change)="changee()" />
          }
          @case ('prix') {
            <shwo-onglet-tarifs [langue]="l" [sites]="referentiel.sites()" [tarifs]="referentiel.tarifs()"
              [peutModifier]="peutModifier()" (change)="changee()" />
          }
          @case ('sites') {
            <shwo-onglet-sites [langue]="l" [sites]="referentiel.sites()" [tarifs]="referentiel.tarifs()"
              [peutModifier]="peutModifier()" (change)="changee()" />
          }
          @case ('enseignants') {
            <shwo-onglet-enseignants [langue]="l" [peutModifier]="peutModifier()" />
          }
          @case ('statistiques') {
            <shwo-onglet-statistiques [langue]="l" [siteId]="siteId()" />
          }
        }
      </shwo-panneau-fiche>
    }
  `,
  styles: `
    .fiche-langue__description {
      margin-bottom: var(--e5); padding: var(--e3) var(--e4); border-radius: var(--rayon-controle);
      background: var(--brume); color: var(--texte);
    }
  `,
})
export class FicheLangue {
  readonly langueId = input.required<string>();
  /** Le site filtré dans la liste ; null : tous les sites. */
  readonly siteId = input<string | null>(null);
  readonly peutModifier = input(false);
  readonly fermer = output<void>();
  readonly modifier = output<Langue>();
  /** Le référentiel a changé : la liste relit ses chiffres. */
  readonly change = output<void>();

  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { modifier: Pencil };
  protected readonly onglet = signal<CleOnglet>('niveaux');

  protected readonly langue = computed(() => this.referentiel.langue(this.langueId()));

  /** Un site ouvert où il manque un prix : l'onglet Prix le signale. */
  private readonly prixManquants = computed(() => {
    const l = this.langue();
    return !!l && this.referentiel.sites().some((s) => {
      const p = preparation(l, this.referentiel.tarifs(), s.id);
      return p.ouverte && !p.sansNiveau && !p.prete;
    });
  });

  protected readonly onglets = computed<OngletFiche[]>(() => {
    const l = this.langue();
    return [
      { cle: 'niveaux', libelle: 'Niveaux', icone: GraduationCap, compteur: l?.niveaux.length ?? 0 },
      { cle: 'prix', libelle: 'Prix et frais', icone: Coins, alerte: this.prixManquants() },
      { cle: 'sites', libelle: 'Sites autorisés', icone: Building2, compteur: l?.sitesActifs.length ?? 0 },
      { cle: 'enseignants', libelle: 'Enseignants', icone: BookOpen },
      { cle: 'statistiques', libelle: 'Statistiques', icone: ChartColumn },
    ];
  });

  protected sousTitre(l: Langue): string {
    const frais = l.fraisInscription > 0 ? `frais d’inscription ${formaterFcfa(l.fraisInscription)} FCFA` : 'sans frais d’inscription';
    return `${plageNiveaux(l.niveaux)} · ${frais}`;
  }

  protected async changee(): Promise<void> {
    await this.referentiel.recharger();
    this.change.emit();
  }
}
