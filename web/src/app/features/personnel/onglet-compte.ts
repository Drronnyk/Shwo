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
  imports: [Bouton, Champ, DatePipe, FormsModule, Icone, Pastille, SuiviSaisie],
  template: `
    <div class="onglet-compte__entete">
      <h3 class="onglet-compte__titre">Compte de connexion</h3>
      @if (compte.value(); as c) {
        <shwo-pastille [ton]="statuts[c.statut].ton">{{ statuts[c.statut].libelle }}</shwo-pastille>
      }
    </div>

    @if (compte.error()) {
      <p class="etat etat--erreur" role="alert">
        <shwo-icone [icone]="icones.alerte" taille="1.15em" />
        <span>Le compte de ce membre n'a pas pu être chargé. Réessayez dans un instant.</span>
      </p>
    } @else if (compte.value(); as c) {
      <section class="feuille" aria-label="Compte de connexion">
        @switch (c.statut) {
          @case ('Actif') {
            <dl class="fiche">
              <dt>Identifiant</dt>
              <dd>{{ c.email }}</dd>
            </dl>
            <p class="onglet-compte__texte">{{ membre().prenom }} se connecte avec cette adresse et son propre mot de passe.</p>
          }
          @case ('Desactive') {
            <p class="onglet-compte__texte">Ce compte est désactivé : {{ membre().prenom }} ne peut plus se connecter.</p>
          }
          @default {
            @if (c.statut === 'Aucun') {
              <p class="onglet-compte__texte">
                {{ membre().prenom }} n'a pas encore de compte. Envoyez une invitation : le lien reçu par e-mail permet de
                choisir son propre mot de passe.
              </p>
            } @else {
              <p class="onglet-compte__texte">
                Invitation envoyée le {{ c.invitationEnvoyeeLe | date: "d MMMM y 'à' HH'h'mm" }} à <strong>{{ c.email }}</strong>.
                @if (c.statut === 'InvitationEnvoyee') {
                  Le lien est valable jusqu'au {{ c.invitationExpireLe | date: "d MMMM 'à' HH'h'mm" }}.
                } @else {
                  Le lien a expiré sans être utilisé : renvoyez l'invitation.
                }
              </p>
            }

            @if (membre().actif) {
              <form class="onglet-compte__formulaire" [shwoSaisie]="email() !== (compte.value()?.email ?? '')" (ngSubmit)="inviter()" novalidate>
                <shwo-champ
                  libelle="Adresse e-mail"
                  pour="email-invitation"
                  aide="L'adresse de la fiche, modifiable. Elle devient celle de la fiche et l'identifiant du compte."
                  [erreur]="erreurEmail()"
                >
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
              <p class="onglet-compte__texte">Réactivez ce membre pour lui envoyer une invitation.</p>
            }
          }
        }
      </section>
    } @else {
      <p class="etat" role="status">Chargement du compte…</p>
    }
  `,
  styles: `
    .onglet-compte__entete {
      display: flex;
      flex-wrap: wrap;
      justify-content: space-between;
      align-items: center;
      gap: var(--e3);
      margin-bottom: var(--e4);
    }

    .onglet-compte__titre {
      font-size: var(--taille-l);
      color: var(--encre);
    }

    .onglet-compte__texte {
      color: var(--texte-doux);
      line-height: 1.5;
    }

    .onglet-compte__texte + .onglet-compte__formulaire,
    .fiche + .onglet-compte__texte {
      margin-top: var(--e4);
    }

    .onglet-compte__formulaire {
      display: flex;
      flex-direction: column;
      align-items: flex-start;
      gap: var(--e4);

      shwo-champ {
        align-self: stretch;
        max-width: 28rem;
      }
    }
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
