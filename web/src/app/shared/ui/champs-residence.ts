import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';
import { Champ } from './champ';
import type { GroupeEtatCivil } from './champs-naissance';

/**
 * Où vit la personne : ville et quartier.
 *   <shwo-champs-residence [groupe]="formulaire.controls.etatCivil" />
 */
@Component({
  selector: 'shwo-champs-residence',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Champ, ReactiveFormsModule],
  template: `
    <div class="formulaire__ligne" [formGroup]="groupe()">
      <shwo-champ libelle="Ville" pour="ville">
        <input id="ville" formControlName="ville" autocomplete="off" maxlength="100" placeholder="Ex. Douala" />
      </shwo-champ>
      <shwo-champ libelle="Quartier" pour="quartier">
        <input id="quartier" formControlName="quartier" autocomplete="off" maxlength="100" placeholder="Ex. Makepe" />
      </shwo-champ>
    </div>
  `,
})
export class ChampsResidence {
  readonly groupe = input.required<GroupeEtatCivil>();
}
