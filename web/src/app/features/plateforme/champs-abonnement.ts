import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { AbonnementCentre, Forfait, SaisieAbonnement } from '../../core/modeles';
import { aujourdhuiIso, unMoisApres } from '../../shared/format/dates';
import { prixForfait } from '../../shared/format/forfait';
import { Champ } from '../../shared/ui/champ';

export type GroupeAbonnement = FormGroup<{
  forfaitId: FormControl<string>;
  debut: FormControl<string>;
  fin: FormControl<string>;
}>;

/** Le forfait et les dates d'un centre : ceux d'aujourd'hui s'il en a, sinon un mois à partir de maintenant. */
export function groupeAbonnement(actuel: AbonnementCentre | null = null): GroupeAbonnement {
  const debut = actuel?.debut ?? aujourdhuiIso();
  const champ = (valeur: string) => new FormControl(valeur, { nonNullable: true, validators: Validators.required });
  return new FormGroup(
    { forfaitId: champ(actuel?.forfaitId ?? ''), debut: champ(debut), fin: champ(actuel?.fin ?? unMoisApres(debut)) },
    { validators: finApresDebut },
  );
}

export function lireAbonnement(groupe: GroupeAbonnement): SaisieAbonnement {
  return groupe.getRawValue();
}

/** Les dates de l'API se comparent comme du texte : « 2027-01-09 » vient avant « 2027-01-10 ». */
function finApresDebut(groupe: AbstractControl<{ debut: string; fin: string }>): ValidationErrors | null {
  const { debut, fin } = groupe.value;
  return debut && fin && fin <= debut ? { ordre: true } : null;
}

/** Les trois champs de l'abonnement, les mêmes à l'ouverture d'un centre et à sa modification. */
@Component({
  selector: 'shwo-champs-abonnement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Champ, ReactiveFormsModule],
  template: `
    <div class="formulaire" [formGroup]="groupe()">
      <shwo-champ libelle="Forfait" pour="abonnement-forfait" [obligatoire]="true" [erreur]="manque('forfaitId', 'Choisissez un forfait.')">
        <select id="abonnement-forfait" formControlName="forfaitId" aria-required="true" aria-describedby="abonnement-forfait-message">
          <option value="" disabled>Choisir un forfait</option>
          @for (c of choix(); track c.id) {
            <option [value]="c.id">{{ c.libelle }}</option>
          }
        </select>
      </shwo-champ>
      <div class="formulaire__ligne">
        <shwo-champ libelle="Date de début" pour="abonnement-debut" [obligatoire]="true" [erreur]="manque('debut', 'Indiquez la date de début.')">
          <input id="abonnement-debut" type="date" formControlName="debut" aria-required="true" aria-describedby="abonnement-debut-message" (change)="suivreLeDebut()" />
        </shwo-champ>
        <shwo-champ
          libelle="Date de fin"
          pour="abonnement-fin"
          [obligatoire]="true"
          aide="L’accès du centre se ferme ce jour-là, sauf renouvellement."
          [erreur]="erreurFin()"
        >
          <input id="abonnement-fin" type="date" formControlName="fin" aria-required="true" aria-describedby="abonnement-fin-message" />
        </shwo-champ>
      </div>
    </div>
  `,
})
export class ChampsAbonnement {
  readonly groupe = input.required<GroupeAbonnement>();
  readonly forfaits = input.required<Forfait[]>();
  /** Vrai après un premier essai d'envoi : toutes les erreurs se montrent. */
  readonly tentee = input(false);

  protected readonly choix = computed(() =>
    this.forfaits().map((f) => {
      const { montant, suite } = prixForfait(f);
      return { id: f.id, libelle: `${f.nom}, ${montant}${suite ? ` ${suite}` : ''}${f.publie ? '' : ' (masqué)'}` };
    }),
  );

  /** Tant que la date de fin n'a pas été choisie à la main, elle reste un mois après le début. */
  protected suivreLeDebut(): void {
    const { debut, fin } = this.groupe().controls;
    if (debut.value && fin.pristine) {
      fin.setValue(unMoisApres(debut.value));
    }
  }

  protected manque(nom: 'forfaitId' | 'debut' | 'fin', message: string): string | null {
    const champ = this.groupe().controls[nom];
    return (this.tentee() || champ.touched) && champ.invalid ? message : null;
  }

  protected erreurFin(): string | null {
    return this.groupe().hasError('ordre')
      ? 'La date de fin doit venir après la date de début.'
      : this.manque('fin', 'Indiquez la date de fin.');
  }
}
