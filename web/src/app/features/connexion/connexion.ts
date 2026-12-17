import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { lireProbleme } from '../../core/api/problemes';
import { Session } from '../../core/session';
import { Bouton } from '../../shared/ui/bouton';
import { BoutonGoogle } from '../../shared/ui/bouton-google';
import { Champ } from '../../shared/ui/champ';
import { Logo } from '../../shared/ui/logo';
import { CarrouselFond } from '../../shared/ui/carrousel-fond';
import { PHOTOS_CONNEXION } from '../../shared/photos-fond';
import { Icone } from '../../shared/ui/icone';
import {
  BellRing, Building2, CircleAlert, CircleHelp, Eye, EyeOff, LockKeyhole, LogIn, Mail, ReceiptText, UserPlus,
} from 'lucide';

@Component({
  selector: 'shwo-connexion',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, BoutonGoogle, CarrouselFond, Champ, Logo, Icone],
  templateUrl: './connexion.html',
  styleUrl: './connexion.scss',
})
export class Connexion {
  /** L'adresse demandée avant d'être renvoyé ici (?retour=…), pour y revenir après la connexion. */
  readonly retour = input<string>();

  protected readonly icones = {
    alerte: CircleAlert, afficher: Eye, masquer: EyeOff, email: Mail, cadenas: LockKeyhole,
    entrer: LogIn, aide: CircleHelp,
  };

  protected readonly photos = PHOTOS_CONNEXION;

  /** Ce que Shwo fait pour un centre de langues, dit en une ligne chacun. */
  protected readonly atouts = [
    { icone: UserPlus, titre: 'Inscriptions rapides', detail: 'Un apprenant, sa langue, son niveau : inscrit en quelques minutes.' },
    { icone: ReceiptText, titre: 'Paiements et reçus', detail: 'Chaque paiement encaissé donne un reçu prêt à remettre.' },
    { icone: BellRing, titre: 'Impayés sous contrôle', detail: 'Les retards de paiement remontent seuls, prêts à être relancés.' },
    { icone: Building2, titre: 'Plusieurs sites, un seul outil', detail: 'Chacun ne voit que son site, le directeur passe de l’un à l’autre.' },
  ];

  private readonly session = inject(Session);
  private readonly router = inject(Router);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    motDePasse: ['', Validators.required],
  });
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly motDePasseVisible = signal(false);
  protected readonly tentee = signal(false);

  protected erreurChamp(nom: 'email' | 'motDePasse'): string | null {
    const champ = this.formulaire.controls[nom];
    if (!this.tentee() || champ.valid) {
      return null;
    }
    if (nom === 'email') {
      return champ.hasError('required') ? 'Saisissez votre adresse e-mail.' : "Cette adresse e-mail n'est pas valide.";
    }
    return 'Saisissez votre mot de passe.';
  }

  protected async seConnecter(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    if (this.formulaire.invalid) {
      return;
    }

    this.envoi.set(true);
    try {
      const { email, motDePasse } = this.formulaire.getRawValue();
      await this.session.connecter(email.trim(), motDePasse);
      await this.router.navigateByUrl(this.retour() ?? '/');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(
        probleme.status === 401
          ? 'E-mail ou mot de passe incorrect. Après 5 essais, le compte est bloqué 15 minutes.'
          : probleme.title,
      );
    } finally {
      this.envoi.set(false);
    }
  }

  /** Réservé pour l'instant aux directeurs et aux secrétaires : l'API explique tout refus. */
  protected async seConnecterAvecGoogle(jetonGoogle: string): Promise<void> {
    this.erreur.set(null);
    this.envoi.set(true);
    try {
      await this.session.connecterAvecGoogle(jetonGoogle);
      await this.router.navigateByUrl(this.retour() ?? '/');
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreur.set(probleme.status === 401 || probleme.status === 403 ? (probleme.detail ?? probleme.title) : probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }
}
