import { ChangeDetectionStrategy, Component, computed, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { CircleAlert, Eye, EyeOff, LockKeyhole, LockKeyholeOpen, UserRound } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { Session } from '../../core/session';
import { prenomDepuisEmail } from '../../shared/format/identite';
import { PHOTOS_CONNEXION } from '../../shared/photos-fond';
import { Avatar } from '../../shared/ui/avatar';
import { Bouton } from '../../shared/ui/bouton';
import { CarrouselFond } from '../../shared/ui/carrousel-fond';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Logo } from '../../shared/ui/logo';
import { MotifNdop } from '../../shared/ui/motif-ndop';

/**
 * L'écran de verrouillage : le poste est en pause, le compte reste affiché et seul son mot de passe
 * est demandé. On reprend sur la page quittée. Pour rendre le poste à quelqu'un d'autre,
 * « Changer de compte » ferme la session et ramène à la page de connexion.
 */
@Component({
  selector: 'shwo-verrouillage',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Avatar, Bouton, CarrouselFond, Champ, Icone, Logo, MotifNdop],
  templateUrl: './verrouillage.html',
  styleUrls: ['../connexion/connexion.scss', './verrouillage.scss'],
})
export class Verrouillage {
  /** La page quittée au moment du verrouillage (?retour=…). */
  readonly retour = input<string>();

  protected readonly icones = {
    alerte: CircleAlert, afficher: Eye, masquer: EyeOff, cadenas: LockKeyhole, ouvrir: LockKeyholeOpen, autre: UserRound,
  };
  protected readonly photos = PHOTOS_CONNEXION;

  protected readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly email = computed(() => this.session.utilisateur()?.email ?? '');
  protected readonly salutation = computed(() => {
    const prenom = prenomDepuisEmail(this.email());
    return prenom ? `Bon retour, ${prenom}.` : 'Bon retour.';
  });

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    motDePasse: ['', Validators.required],
  });
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly motDePasseVisible = signal(false);
  protected readonly tentee = signal(false);
  /**
   * Le champ reste en lecture seule jusqu'à ce qu'on le touche : le navigateur ne peut pas y glisser
   * un mot de passe enregistré à l'ouverture. Un poste verrouillé doit vraiment redemander le mot de passe.
   */
  protected readonly touche = signal(false);

  protected readonly erreurMotDePasse = computed(() =>
    this.tentee() && this.formulaire.controls.motDePasse.invalid ? 'Saisissez votre mot de passe.' : null,
  );

  protected async deverrouiller(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    this.envoi.set(true);
    try {
      await this.session.deverrouiller(this.formulaire.getRawValue().motDePasse);
      await this.router.navigateByUrl(this.retour() ?? '/');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.formulaire.reset();
      this.erreur.set(
        probleme.status === 401
          ? 'Mot de passe incorrect. Après 5 essais, le compte est bloqué 15 minutes.'
          : probleme.title,
      );
    } finally {
      this.envoi.set(false);
    }
  }
}
