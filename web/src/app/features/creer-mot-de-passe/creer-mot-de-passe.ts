import { ChangeDetectionStrategy, Component, computed, inject, input, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Check, CircleAlert, CircleCheck, Circle, Eye, EyeOff, KeyRound, LockKeyhole, LogIn } from 'lucide';
import { AuthApi } from '../../core/api/auth-api';
import { lireProbleme } from '../../core/api/problemes';
import { motDePasseConforme, reglesMotDePasse } from '../../shared/format/mot-de-passe';
import { PHOTOS_CONNEXION } from '../../shared/photos-fond';
import { Bouton } from '../../shared/ui/bouton';
import { CarrouselFond } from '../../shared/ui/carrousel-fond';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';

/**
 * La page ouverte depuis l'e-mail d'invitation (/creer-mot-de-passe?jeton=…) : le membre du personnel choisit son
 * mot de passe, en voyant les règles se cocher au fil de la saisie. Le lien ne sert qu'une fois.
 */
@Component({
  selector: 'shwo-creer-mot-de-passe',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, RouterLink, Bouton, CarrouselFond, Champ, Icone, Logo],
  templateUrl: './creer-mot-de-passe.html',
  styleUrls: ['../connexion/connexion.scss', './creer-mot-de-passe.scss'],
})
export class CreerMotDePasse {
  /** Le jeton du lien de l'e-mail (?jeton=…). */
  readonly jeton = input<string>();

  private readonly api = inject(AuthApi);
  protected readonly photos = PHOTOS_CONNEXION;
  protected readonly icones = {
    alerte: CircleAlert, afficher: Eye, masquer: EyeOff, cadenas: LockKeyhole, cle: KeyRound, entrer: LogIn,
    regleOk: CircleCheck, regleAttente: Circle, succes: Check,
  };

  /** L'adresse du compte, si le lien est encore valable. */
  protected readonly invitation = resource({
    // Sans jeton, rien à vérifier : la page dit tout de suite que le lien n'est pas valable.
    params: () => this.jeton() || undefined,
    loader: ({ params }) => this.api.verifierInvitation(params),
  });

  protected readonly lienInvalide = computed(() => !this.jeton() || !!this.invitation.error());

  protected readonly motDePasse = signal('');
  protected readonly confirmation = signal('');
  protected readonly visible = signal(false);
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly termine = signal(false);

  protected readonly regles = computed(() => reglesMotDePasse(this.motDePasse()));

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
    if (this.erreurMotDePasse() || this.erreurConfirmation()) {
      return;
    }

    this.envoi.set(true);
    try {
      await this.api.accepterInvitation(this.jeton() ?? '', this.motDePasse(), this.confirmation());
      this.termine.set(true);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
