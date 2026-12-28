import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert, LockKeyhole, LockKeyholeOpen, Plus } from 'lucide';
import { PlateformeApi } from '../../core/api/centre-api';
import { ForfaitsApi } from '../../core/api/forfaits-api';
import { lireProbleme } from '../../core/api/problemes';
import { Session } from '../../core/session';
import { CentrePlateforme, Forfait, InvitationRenvoyee } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { ChampsAbonnement, groupeAbonnement, lireAbonnement } from './champs-abonnement';
import { FormulaireAbonnement } from './formulaire-abonnement';
import { FormulaireInvitation, invitationExpiree } from './formulaire-invitation';

/**
 * L'onglet Centres de l'administrateur de la plateforme : les centres de langues clients de Shwo.
 * Il en voit la taille et l'état, jamais les données. Il peut ouvrir un centre (avec son premier
 * directeur, invité par e-mail, et son abonnement), changer son abonnement, le bloquer ou le débloquer.
 */
@Component({
  selector: 'shwo-centres-plateforme',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ActionsPanneau, Bouton, Champ, ChampsAbonnement, Chargement, DatePipe, FormulaireAbonnement, FormulaireInvitation, Icone, PanneauFiche, Pastille, ReactiveFormsModule, SuiviSaisie,
  ],
  templateUrl: './centres.html',
  styleUrl: './centres.scss',
})
export class CentresPlateforme implements OnInit {
  private readonly api = inject(PlateformeApi);
  private readonly forfaitsApi = inject(ForfaitsApi);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  private readonly session = inject(Session);
  protected readonly icones = { alerte: CircleAlert, ajouter: Plus, bloquer: LockKeyhole, debloquer: LockKeyholeOpen };

  protected readonly centres = signal<CentrePlateforme[]>([]);
  protected readonly chargement = signal(true);
  protected readonly echecChargement = signal<string | null>(null);
  protected readonly actifs = computed(() => this.centres().filter((c) => c.actif && !this.aEcheance(c)).length);
  protected readonly forfaits = signal<Forfait[]>([]);
  /** Le centre dont le panneau « Abonnement » est ouvert. */
  protected readonly abonnementDe = signal<CentrePlateforme | null>(null);

  /** Le centre dont on renvoie l'invitation du directeur. */
  protected readonly invitationDe = signal<CentrePlateforme | null>(null);
  protected readonly invitationExpiree = invitationExpiree;

  /** Le centre de l'administrateur : il ne peut pas le suspendre, il s'en couperait lui-même. */
  protected readonly monCentre = computed(() => this.session.utilisateur()?.centreId ?? null);

  protected readonly formulaireOuvert = signal(false);
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    nomCentre: ['', [Validators.required, Validators.maxLength(100)]],
    emailDirecteur: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    abonnement: groupeAbonnement(),
  });

  async ngOnInit(): Promise<void> {
    await this.charger();
  }

  protected erreurChamp(nom: 'nomCentre' | 'emailDirecteur'): string | null {
    const champ = this.formulaire.controls[nom];
    if (!(this.tentee() || champ.touched) || champ.valid) {
      return null;
    }
    return {
      nomCentre: champ.hasError('required') ? 'Saisissez le nom du centre.' : 'Le nom ne peut pas dépasser 100 caractères.',
      emailDirecteur: champ.hasError('required')
        ? 'Saisissez l’adresse e-mail du directeur : c’est son identifiant de connexion.'
        : 'Cette adresse e-mail n’est pas valide.',
    }[nom];
  }

  protected ouvrirFormulaire(): void {
    this.formulaire.reset();
    this.tentee.set(false);
    this.erreur.set(null);
    this.formulaireOuvert.set(true);
  }

  protected fermerFormulaire(): void {
    this.formulaireOuvert.set(false);
  }

  protected async creer(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    const v = this.formulaire.getRawValue();
    this.envoi.set(true);
    try {
      const { emailEnvoye } = await this.api.creer({
        nomCentre: v.nomCentre.trim(),
        emailDirecteur: v.emailDirecteur.trim(),
        abonnement: lireAbonnement(this.formulaire.controls.abonnement),
      });
      this.notifications.afficher(
        emailEnvoye
          ? `Centre « ${v.nomCentre.trim()} » ouvert. Son directeur reçoit une invitation à ${v.emailDirecteur.trim()}.`
          : `Centre « ${v.nomCentre.trim()} » ouvert, mais l’e-mail d’invitation n’est pas parti. Renvoyez-le depuis la liste.`,
      );
      this.formulaireOuvert.set(false);
      await this.charger();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  /** L'échéance est passée : le centre est bloqué, même si l'administrateur ne l'a pas bloqué lui-même. */
  protected aEcheance(centre: CentrePlateforme): boolean {
    return centre.abonnement?.etat === 'Termine';
  }

  protected abonnementEnregistre(apres: CentrePlateforme): void {
    this.remplacer(apres);
    this.abonnementDe.set(null);
    this.notifications.afficher(`Abonnement de « ${apres.nom} » enregistré.`);
  }

  protected invitationRenvoyee({ centre, emailEnvoye }: InvitationRenvoyee): void {
    this.remplacer(centre);
    this.invitationDe.set(null);
    this.notifications.afficher(
      emailEnvoye
        ? `Invitation renvoyée à ${centre.invitationDirecteur?.email}.`
        : 'L’e-mail d’invitation n’est pas parti. Réessayez dans quelques minutes.',
    );
  }

  private remplacer(apres: CentrePlateforme): void {
    this.centres.update((liste) => liste.map((c) => (c.id === apres.id ? apres : c)));
  }

  protected async changerEtat({ id, nom, actif }: CentrePlateforme): Promise<void> {
    await this.confirmation.demander({
      operation: `${actif ? 'bloquer' : 'débloquer'} « ${nom} »`,
      consequence: actif
        ? 'Tous ses comptes sont déconnectés et ne pourront plus se connecter. Ses données restent.'
        : 'Ses comptes retrouvent l’accès.',
      bouton: actif ? 'Bloquer' : 'Débloquer',
      danger: actif,
      faire: async () => {
        this.remplacer(await (actif ? this.api.suspendre(id) : this.api.reactiver(id)));
        this.notifications.afficher(
          actif
            ? `« ${nom} » est bloqué : ses comptes ne peuvent plus se connecter. Ses données restent.`
            : `« ${nom} » est débloqué : ses comptes retrouvent l’accès.`,
        );
      },
    });
  }

  private async charger(): Promise<void> {
    try {
      const [centres, forfaits] = await Promise.all([this.api.lister(), this.forfaitsApi.lister()]);
      this.centres.set(centres);
      this.forfaits.set(forfaits);
      this.echecChargement.set(null);
    } catch (e) {
      this.echecChargement.set(lireProbleme(e).title);
    } finally {
      this.chargement.set(false);
    }
  }
}
