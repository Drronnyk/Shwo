import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, output, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { PlateformeApi } from '../../core/api/centre-api';
import { lireProbleme } from '../../core/api/problemes';
import { CentrePlateforme, InvitationRenvoyee } from '../../core/modeles';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';

/** Le lien ne vaut plus rien : le directeur ne peut plus activer son compte sans une nouvelle invitation. */
export function invitationExpiree(centre: CentrePlateforme, maintenant = Date.now()): boolean {
  const expireLe = centre.invitationDirecteur?.expireLe;
  return !!centre.invitationDirecteur && (!expireLe || new Date(expireLe).getTime() <= maintenant);
}

/** Renvoyer son invitation au directeur qui n'a pas encore activé son compte, en corrigeant l'adresse au besoin. */
@Component({
  selector: 'shwo-formulaire-invitation',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, DatePipe, Icone, ReactiveFormsModule],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="formulaire-invitation" [chargement]="envoi()">Renvoyer l’invitation</button>
    </ng-template>

    <form id="formulaire-invitation" class="formulaire" (submit)="$event.preventDefault(); renvoyer()" novalidate>
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert"><shwo-icone [icone]="alerte" taille="1.15em" /><span>{{ message }}</span></p>
      }
      <p>
        @if (expiree()) {
          Le lien envoyé au directeur a expiré avant qu’il active son compte.
        } @else {
          Le directeur n’a pas encore activé son compte. Son lien est valable jusqu’au
          {{ centre().invitationDirecteur?.expireLe | date: 'd MMMM à HH:mm' }}.
        }
        Un nouveau lien remplacera le précédent.
      </p>
      <shwo-champ libelle="E-mail du directeur" pour="invitation-email" [obligatoire]="true" aide="Corrigez l’adresse si elle est fausse." [erreur]="erreurEmail()">
        <input id="invitation-email" type="email" inputmode="email" [formControl]="email" autocomplete="off" aria-required="true" aria-describedby="invitation-email-message" />
      </shwo-champ>
    </form>
  `,
})
export class FormulaireInvitation implements OnInit {
  readonly centre = input.required<CentrePlateforme>();
  readonly renvoyee = output<InvitationRenvoyee>();
  readonly annuler = output();

  private readonly api = inject(PlateformeApi);
  protected readonly alerte = CircleAlert;
  protected readonly email = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] });
  protected readonly expiree = computed(() => invitationExpiree(this.centre()));
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly erreurEmail = signal<string | null>(null);

  ngOnInit(): void {
    this.email.setValue(this.centre().invitationDirecteur?.email ?? '');
  }

  protected async renvoyer(): Promise<void> {
    this.erreur.set(null);
    this.erreurEmail.set(this.email.invalid ? 'Saisissez une adresse e-mail valide.' : null);
    if (this.email.invalid) {
      return;
    }
    this.envoi.set(true);
    try {
      this.renvoyee.emit(await this.api.renvoyerInvitation(this.centre().id, this.email.value.trim()));
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
