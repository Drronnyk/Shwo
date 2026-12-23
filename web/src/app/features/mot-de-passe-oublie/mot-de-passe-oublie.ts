import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormControl, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CircleAlert, Mail, Send } from 'lucide';
import { AuthApi } from '../../core/api/auth-api';
import { lireProbleme } from '../../core/api/problemes';
import { PHOTOS_CONNEXION } from '../../shared/photos-fond';
import { Bouton } from '../../shared/ui/bouton';
import { CarrouselFond } from '../../shared/ui/carrousel-fond';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';

/**
 * « Mot de passe oublié » : on saisit son adresse, un lien part par e-mail. La page répond la même chose
 * que l'adresse existe ou non, comme l'API : elle ne dit pas qui a un compte.
 */
@Component({
  selector: 'shwo-mot-de-passe-oublie',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, ReactiveFormsModule, RouterLink, Bouton, CarrouselFond, Champ, Icone, Logo],
  templateUrl: './mot-de-passe-oublie.html',
  styleUrls: ['../connexion/connexion.scss', './mot-de-passe-oublie.scss'],
})
export class MotDePasseOublie {
  private readonly api = inject(AuthApi);
  protected readonly photos = PHOTOS_CONNEXION;
  protected readonly icones = { alerte: CircleAlert, email: Mail, envoyer: Send };

  protected readonly email = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] });
  protected readonly erreurEmail = signal<string | null>(null);
  protected readonly erreur = signal<string | null>(null);
  protected readonly envoi = signal(false);

  /** L'adresse de la demande envoyée : la page passe alors à « Lien demandé ». */
  protected readonly demandePour = signal<string | null>(null);

  protected async demander(): Promise<void> {
    this.erreur.set(null);
    this.email.setValue(this.email.value.trim());
    this.erreurEmail.set(
      this.email.valid
        ? null
        : this.email.hasError('required') ? 'Saisissez votre adresse e-mail.' : "Cette adresse e-mail n'est pas valide.",
    );
    if (this.email.invalid) {
      return;
    }

    this.envoi.set(true);
    try {
      await this.api.demanderReinitialisation(this.email.value);
      this.demandePour.set(this.email.value);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  protected recommencer(): void {
    this.demandePour.set(null);
  }
}
