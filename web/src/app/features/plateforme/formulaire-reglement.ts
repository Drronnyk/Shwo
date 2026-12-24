import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { DatePipe } from '@angular/common';
import { CircleAlert } from 'lucide';
import { FacturesApi } from '../../core/api/factures-api';
import { lireProbleme } from '../../core/api/problemes';
import { Facture, ModePaiement } from '../../core/modeles';
import { TOUS_LES_MODES } from '../../core/moyens-paiement';
import { libelleMode } from '../../shared/format/libelles';
import { FcfaPipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

/** L'administrateur note qu'un centre a payé sa facture. Renvoie toutes les factures à jour. */
@Component({
  selector: 'shwo-formulaire-reglement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, DatePipe, FcfaPipe, Icone, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="formulaire-reglement" [chargement]="envoi()">Noter le paiement</button>
    </ng-template>

    <form id="formulaire-reglement" class="formulaire" [formGroup]="formulaire" [shwoSaisie]="formulaire" (ngSubmit)="enregistrer()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert"><shwo-icone [icone]="alerte" taille="1.15em" /><span>{{ message }}</span></p>
      }
      @let f = facture();
      <p>
        <strong>{{ f.montantFcfa | fcfa }}</strong> reçus de <strong>{{ f.centre }}</strong> pour un mois de forfait {{ f.forfait }},
        échéance du {{ f.echeance | date: 'd MMMM y' }}.
      </p>
      <shwo-champ libelle="Moyen de paiement" pour="reglement-mode">
        <select id="reglement-mode" formControlName="mode">
          @for (m of modes; track m) {
            <option [value]="m">{{ libelleMode(m) }}</option>
          }
        </select>
      </shwo-champ>
      <shwo-champ libelle="Référence" pour="reglement-reference">
        <input id="reglement-reference" formControlName="reference" maxlength="100" autocomplete="off" aria-describedby="reglement-reference-message" />
      </shwo-champ>
    </form>
  `,
})
export class FormulaireReglement {
  readonly facture = input.required<Facture>();
  readonly enregistre = output<Facture[]>();
  readonly annuler = output();

  private readonly api = inject(FacturesApi);
  protected readonly alerte = CircleAlert;
  protected readonly modes = TOUS_LES_MODES;
  protected readonly libelleMode = libelleMode;
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({ mode: 'OrangeMoney' as ModePaiement, reference: '' });
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  protected async enregistrer(): Promise<void> {
    const { mode, reference } = this.formulaire.getRawValue();
    this.erreur.set(null);
    this.envoi.set(true);
    try {
      this.enregistre.emit(await this.api.regler(this.facture().id, { mode, reference: reference.trim() || null }));
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
