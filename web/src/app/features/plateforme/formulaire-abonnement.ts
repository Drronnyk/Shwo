import { ChangeDetectionStrategy, Component, OnInit, inject, input, output, signal } from '@angular/core';
import { CircleAlert } from 'lucide';
import { PlateformeApi } from '../../core/api/centre-api';
import { lireProbleme } from '../../core/api/problemes';
import { CentrePlateforme, Forfait } from '../../core/modeles';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { ReactiveFormsModule } from '@angular/forms';
import { ChampsAbonnement, GroupeAbonnement, groupeAbonnement, lireAbonnement } from './champs-abonnement';

/** Donner un abonnement à un centre déjà ouvert, le renouveler ou en changer le forfait. Renvoie le centre à jour. */
@Component({
  selector: 'shwo-formulaire-abonnement',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, ChampsAbonnement, Icone, ReactiveFormsModule, SuiviSaisie],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="formulaire-abonnement" [chargement]="envoi()">Enregistrer</button>
    </ng-template>

    <form id="formulaire-abonnement" class="formulaire" [formGroup]="groupe" [shwoSaisie]="groupe" (ngSubmit)="enregistrer()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert"><shwo-icone [icone]="alerte" taille="1.15em" /><span>{{ message }}</span></p>
      }
      <shwo-champs-abonnement [groupe]="groupe" [forfaits]="forfaits()" [tentee]="tentee()" />
    </form>
  `,
})
export class FormulaireAbonnement implements OnInit {
  readonly centre = input.required<CentrePlateforme>();
  readonly forfaits = input.required<Forfait[]>();
  readonly enregistre = output<CentrePlateforme>();
  readonly annuler = output();

  private readonly api = inject(PlateformeApi);
  protected readonly alerte = CircleAlert;
  protected groupe: GroupeAbonnement = groupeAbonnement();
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);

  ngOnInit(): void {
    this.groupe = groupeAbonnement(this.centre().abonnement);
  }

  protected async enregistrer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.groupe.invalid) {
      return;
    }
    this.envoi.set(true);
    try {
      this.enregistre.emit(await this.api.definirAbonnement(this.centre().id, lireAbonnement(this.groupe)));
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
