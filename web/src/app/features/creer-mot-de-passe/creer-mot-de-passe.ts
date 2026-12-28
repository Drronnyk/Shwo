import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Check, CircleAlert, CircleCheck, Circle, Eye, EyeOff, KeyRound, LockKeyhole, LogIn, Mail, UserRound } from 'lucide';
import { AuthApi } from '../../core/api/auth-api';
import { Invitation } from '../../core/modeles';
import { lireProbleme } from '../../core/api/problemes';
import { motDePasseConforme, reglesMotDePasse } from '../../shared/format/mot-de-passe';
import { PHOTOS_CONNEXION } from '../../shared/photos-fond';
import { Bouton } from '../../shared/ui/bouton';
import { CarrouselFond } from '../../shared/ui/carrousel-fond';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';
import { SaisieSecrete } from '../../shared/ui/saisie-secrete';

/** D'où vient le lien : l'invitation d'un membre du personnel, ou « mot de passe oublié ». */
export type ModeMotDePasse = 'invitation' | 'reinitialisation';

/** La même limite que le serveur. */
const LONGUEUR_MAX_NOM = 80;

/** Ce que la page dit dans chaque cas ; le formulaire et les règles, eux, sont les mêmes. */
const TEXTES = {
  invitation: {
    accroche: "Bienvenue dans l'équipe,",
    accent: 'votre compte vous attend.',
    description: "Confirmez votre nom et choisissez votre mot de passe pour activer votre accès. Il est strictement personnel et confidentiel.",
    titre: 'Créez votre mot de passe',
    termine: 'Votre compte est prêt. Connectez-vous avec votre adresse e-mail et ce mot de passe.',
    lienInvalide: "Ce lien d'invitation a expiré ou a déjà été utilisé. Une nouvelle invitation est nécessaire pour activer votre compte.",
  },
  directeur: {
    accroche: 'Votre centre est ouvert,',
    accent: 'il ne manque que vous.',
    description: 'Indiquez votre nom et choisissez votre mot de passe. Il est strictement personnel et confidentiel.',
    titre: 'Activez votre compte',
    termine: 'Votre compte est prêt. Connectez-vous avec votre adresse e-mail et ce mot de passe.',
    lienInvalide: '',
  },
  reinitialisation: {
    accroche: 'Un nouveau mot de passe,',
    accent: 'et votre accès est rétabli.',
    description: "Définissez votre nouveau mot de passe. Il est strictement personnel et confidentiel.",
    titre: 'Nouveau mot de passe',
    termine: "L'ancien mot de passe n'est plus valable et vos autres appareils ont été déconnectés. Connectez-vous avec le nouveau.",
    lienInvalide: 'Ce lien a expiré ou a déjà été utilisé. Vous pouvez en demander un nouveau par e-mail.',
  },
} as const;

/**
 * La page ouverte depuis un e-mail de Shwo : l'invitation (/creer-mot-de-passe?jeton=…) ou « mot de passe oublié »
 * (/reinitialiser-mot-de-passe?jeton=…). La personne choisit son mot de passe, en voyant les règles se cocher au fil
 * de la saisie. Le lien ne sert qu'une fois.
 */
@Component({
  selector: 'shwo-creer-mot-de-passe',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, FormsModule, RouterLink, Bouton, CarrouselFond, Champ, Icone, Logo, SaisieSecrete],
  templateUrl: './creer-mot-de-passe.html',
  styleUrls: ['../connexion/connexion.scss', './creer-mot-de-passe.scss'],
})
export class CreerMotDePasse {
  /** Le jeton du lien de l'e-mail (?jeton=…). */
  readonly jeton = input<string>();

  /** Donné par la route (data.mode). */
  readonly mode = input<ModeMotDePasse>('invitation');

  private readonly api = inject(AuthApi);
  protected readonly photos = PHOTOS_CONNEXION;
  protected readonly icones = {
    alerte: CircleAlert, afficher: Eye, masquer: EyeOff, cadenas: LockKeyhole, cle: KeyRound, entrer: LogIn, email: Mail, personne: UserRound,
    regleOk: CircleCheck, regleAttente: Circle, succes: Check,
  };

  /** Ce que porte le lien d'invitation ; undefined après un oubli, où l'on ne demande que le mot de passe. */
  private readonly invitation = computed((): Invitation | undefined => {
    const lien = this.lien.hasValue() ? this.lien.value() : undefined;
    return lien && 'premierDirecteur' in lien ? (lien as Invitation) : undefined;
  });

  protected readonly premierDirecteur = computed(() => !!this.invitation()?.premierDirecteur);

  protected readonly textes = computed(() => (this.premierDirecteur() ? TEXTES.directeur : TEXTES[this.mode()]));

  /** L'adresse du compte, si le lien est encore valable. */
  protected readonly lien = resource({
    // Sans jeton, rien à vérifier : la page dit tout de suite que le lien n'est pas valable.
    params: () => this.jeton() || undefined,
    loader: ({ params }) =>
      this.mode() === 'invitation' ? this.api.verifierInvitation(params) : this.api.verifierReinitialisation(params),
  });

  protected readonly lienInvalide = computed(() => !this.jeton() || !!this.lien.error());

  protected readonly longueurMaxNom = LONGUEUR_MAX_NOM;
  /** Préremplis avec la fiche, quand la personne en a une : elle confirme ou corrige. */
  protected readonly prenom = linkedSignal(() => this.invitation()?.prenom ?? '');
  protected readonly nom = linkedSignal(() => this.invitation()?.nom ?? '');
  protected readonly motDePasse = signal('');
  protected readonly confirmation = signal('');
  protected readonly visible = signal(false);
  protected readonly confirmationVisible = signal(false);
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly termine = signal(false);

  protected readonly regles = computed(() => reglesMotDePasse(this.motDePasse()));

  protected readonly erreurPrenom = computed(() =>
    this.tentee() && this.mode() === 'invitation' && !this.prenom().trim() ? 'Saisissez votre prénom.' : null,
  );

  protected readonly erreurNom = computed(() =>
    this.tentee() && this.mode() === 'invitation' && !this.nom().trim() ? 'Saisissez votre nom.' : null,
  );

  protected readonly erreurMotDePasse = computed(() =>
    this.tentee() && !motDePasseConforme(this.motDePasse()) ? 'Le mot de passe ne respecte pas encore toutes les règles.' : null,
  );

  protected readonly erreurConfirmation = computed(() => {
    if (!this.tentee()) {
      return null;
    }
    if (!this.confirmation()) {
      return 'Saisissez une seconde fois le mot de passe.';
    }
    return this.confirmation() === this.motDePasse() ? null : 'Les deux mots de passe ne sont pas identiques.';
  });

  protected async valider(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.erreurPrenom() || this.erreurNom() || this.erreurMotDePasse() || this.erreurConfirmation()) {
      return;
    }

    this.envoi.set(true);
    try {
      const saisie = [this.jeton() ?? '', this.motDePasse(), this.confirmation()] as const;
      await (this.mode() === 'invitation'
        ? this.api.accepterInvitation(...saisie, this.prenom().trim(), this.nom().trim())
        : this.api.reinitialiserParLien(...saisie));
      this.termine.set(true);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
