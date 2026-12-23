import { ChangeDetectionStrategy, Component, input, model, output } from '@angular/core';
import { ChevronLeft, ChevronRight } from 'lucide';
import { PeriodeTableau } from '../../core/modeles';
import { Icone } from '../../shared/ui/icone';

const PERIODES: { cle: PeriodeTableau; libelle: string }[] = [
  { cle: 'Mois', libelle: 'Mois' },
  { cle: 'Trimestre', libelle: 'Trimestre' },
  { cle: 'Annee', libelle: 'Année' },
];

/**
 * Le filtre du tableau de bord, sur une seule ligne au-dessus de tout ce qu'il règle :
 * la durée (mois, trimestre, année), puis la période d'avant ou d'après.
 */
@Component({
  selector: 'shwo-filtre-periode',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Icone],
  template: `
    <div class="periodes" role="radiogroup" aria-label="Durée regardée">
      @for (p of periodes; track p.cle) {
        <button type="button" role="radio" class="periode" [attr.aria-checked]="periode() === p.cle"
                (click)="periode.set(p.cle)">{{ p.libelle }}</button>
      }
    </div>
    <div class="navigation">
      <button type="button" class="fleche" aria-label="Période précédente" (click)="naviguer.emit(-1)">
        <shwo-icone [icone]="icones.precedent" taille="1.1em" />
      </button>
      <span class="libelle" aria-live="polite">{{ libelle() }}</span>
      <button type="button" class="fleche" aria-label="Période suivante" [disabled]="enCours()" (click)="naviguer.emit(1)">
        <shwo-icone [icone]="icones.suivant" taille="1.1em" />
      </button>
    </div>
    @if (!enCours()) {
      <button type="button" class="retour" (click)="aujourdhui.emit()">Revenir à aujourd’hui</button>
    }
  `,
  styles: `
    :host { display: flex; flex-wrap: wrap; align-items: center; gap: var(--e3) var(--e4); }
    .periodes { display: inline-flex; padding: 3px; border: var(--filet) solid var(--trait); border-radius: 999px; background: var(--surface); }
    .periode {
      padding: var(--e2) var(--e4); border: 0; border-radius: 999px; background: transparent;
      color: var(--texte-doux); font: inherit; font-size: var(--taille-s); font-weight: 600; cursor: pointer;
      transition: background var(--duree), color var(--duree);
    }
    .periode:hover { color: var(--encre); }
    .periode[aria-checked='true'] { background: var(--amethyste); color: var(--sur-action); }
    .periode:focus-visible, .fleche:focus-visible { outline: none; box-shadow: var(--focus); }
    .navigation { display: inline-flex; align-items: center; gap: var(--e2); }
    .fleche {
      display: grid; place-items: center; width: 2.25rem; height: 2.25rem;
      border: var(--filet) solid var(--trait); border-radius: 50%; background: var(--surface); color: var(--encre); cursor: pointer;
    }
    .fleche:hover:not(:disabled) { border-color: var(--amethyste); color: var(--amethyste); }
    .fleche:disabled { opacity: 0.4; cursor: default; }
    .libelle { min-width: 10.5rem; text-align: center; font-weight: 600; color: var(--encre); }
    .retour {
      padding: 0; border: 0; background: none; color: var(--amethyste); font: inherit; font-size: var(--taille-s);
      font-weight: 600; cursor: pointer; text-decoration: underline; text-underline-offset: 3px;
    }
    @media (max-width: 600px) {
      .navigation { flex: 1 1 100%; justify-content: space-between; }
      .libelle { min-width: 0; flex: 1; }
    }
  `,
})
export class FiltrePeriode {
  readonly periode = model.required<PeriodeTableau>();
  /** « Décembre 2026 » : la période affichée. */
  readonly libelle = input.required<string>();
  /** La période contient aujourd'hui : rien à voir après. */
  readonly enCours = input.required<boolean>();
  readonly naviguer = output<-1 | 1>();
  readonly aujourdhui = output<void>();

  protected readonly periodes = PERIODES;
  protected readonly icones = { precedent: ChevronLeft, suivant: ChevronRight };
}
