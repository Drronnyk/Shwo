import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { CircleAlert, Send } from 'lucide';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { CompteMembre, MembrePersonnel, StatutCompteMembre } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Pastille, TonPastille } from '../../shared/ui/pastille';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';

const STATUTS: Record<StatutCompteMembre, { libelle: string; ton: TonPastille }> = {
  Aucun: { libelle: 'Pas de compte', ton: 'neutre' },
  InvitationEnvoyee: { libelle: 'Invitation envoyée', ton: 'attente' },
  InvitationExpiree: { libelle: 'Invitation expirée', ton: 'alerte' },
  Actif: { libelle: 'Compte actif', ton: 'actif' },
  Desactive: { libelle: 'Compte désactivé', ton: 'neutre' },
};

/**
 * L'onglet « Compte de connexion » de la fiche d'un membre : le directeur envoie une invitation à l'adresse de la
 * fiche (qu'il peut corriger), et le membre choisit lui-même son mot de passe depuis le lien reçu.
 */
@Component({
  selector: 'shwo-onglet-compte',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Champ, Chargement, DatePipe, FormsModule, Icone, Pastille, SuiviSaisie],
  template: `
    @if (compte.error()) {
      <p class="etat etat--erreur" role="alert">
        <shwo-icone [icone]="icones.alerte" taille="1.15em" />
        <span>Le compte n'a pas pu être chargé. Réessayez dans un instant.</span>
      </p>
    } @else if (compte.value(); as c) {
      <section class="rubrique" aria-labelledby="titre-compte">
        <div class="rubrique__entete">
          <h3 id="titre-compte" class="rubrique__titre">Compte de connexion</h3>
          <shwo-pastille [ton]="statuts[c.statut].ton">{{ statuts[c.statut].libelle }}</shwo-pastille>
        </div>

        @if (c.statut === 'Actif') {
          <dl class="fiche">
            <dt>Identifiant</dt>
            <dd>{{ c.email }}</dd>
          </dl>
        } @else if (c.statut !== 'Desactive') {
          @if (c.statut !== 'Aucun') {
            <dl class="fiche">
              <dt>Envoyée à</dt>
              <dd>{{ c.email }}</dd>
              <dt>Envoyée le</dt>
              <dd>{{ c.invitationEnvoyeeLe | date: "d MMMM y 'à' HH'h'mm" }}</dd>
              <dt>{{ c.statut === 'InvitationEnvoyee' ? 'Expire le' : 'Expirée le' }}</dt>
              <dd>{{ c.invitationExpireLe | date: "d MMMM y 'à' HH'h'mm" }}</dd>
            </dl>
          }

          @if (membre().actif) {
            <form class="invitation" [shwoSaisie]="email() !== (compte.value()?.email ?? '')" (ngSubmit)="inviter()" novalidate>
              <shwo-champ libelle="E-mail" pour="email-invitation" aide="Sera son identifiant." [erreur]="erreurEmail()">
                <input
                  id="email-invitation"
                  name="email"
                  type="email"
                  inputmode="email"
                  autocomplete="off"
                  placeholder="prenom@exemple.com"
                  [ngModel]="email()"
                  (ngModelChange)="email.set($event)"
                  aria-describedby="email-invitation-message"
                />
              </shwo-champ>
              <button shwoBouton type="submit" [chargement]="envoi()">
                <shwo-icone [icone]="icones.envoyer" taille="1.1em" />
                {{ c.statut === 'Aucun' ? 'Envoyer une invitation' : "Renvoyer l'invitation" }}
              </button>
            </form>
          } @else {
            <p class="rubrique__aide">Réactivez ce membre pour l'inviter.</p>
          }
        }
      </section>
    } @else {
      <shwo-chargement libelle="Chargement du compte…" />
    }
  `,
  styles: `
    .invitation { display: flex; flex-direction: column; align-items: flex-end; gap: var(--e4); }
    .invitation shwo-champ { align-self: stretch; }
  `,
})
export class OngletCompte {
  readonly membre = input.required<MembrePersonnel>();
  /** Après une invitation : l'adresse de la fiche a pu changer. */
  readonly change = output<void>();

  private readonly api = inject(PersonnelApi);
  private readonly notifications = inject(Notifications);
  protected readonly statuts = STATUTS;
  protected readonly icones = { alerte: CircleAlert, envoyer: Send };

  protected readonly compte = resource({
    params: () => this.membre().id,
    loader: ({ params }) => this.api.compte(params),
  });

  protected readonly email = linkedSignal(() => this.compte.value()?.email ?? '');
  protected readonly envoi = signal(false);
  private readonly erreurApi = signal<string | null>(null);
  private readonly tentee = signal(false);

  protected readonly erreurEmail = computed(() => {
    if (this.erreurApi()) {
      return this.erreurApi();
    }
    if (!this.tentee()) {
      return null;
    }
    const email = this.email().trim();
    if (!email) {
      return "Saisissez l'adresse où envoyer l'invitation.";
    }
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email) ? null : "Cette adresse e-mail n'est pas valide.";
  });

  protected async inviter(): Promise<void> {
    this.tentee.set(true);
    this.erreurApi.set(null);
    if (this.erreurEmail()) {
      return;
    }

    this.envoi.set(true);
    try {
      const compte: CompteMembre = await this.api.inviter(this.membre().id, this.email().trim());
      this.compte.set(compte);
      this.tentee.set(false);
      if (compte.emailEnvoye === false) {
        this.notifications.afficher(
          "Le compte est prêt, mais l'e-mail n'est pas parti. Réessayez avec « Renvoyer l'invitation ».",
          'erreur',
        );
      } else {
        this.notifications.afficher(`Invitation envoyée à ${compte.email}.`);
      }
      this.change.emit();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreurApi.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
