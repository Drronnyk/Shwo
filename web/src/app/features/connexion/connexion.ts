import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CentreAuChoix, Probleme, lireCentresAuChoix, lireProbleme } from '../../core/api/problemes';
import { Session } from '../../core/session';
import { Bouton } from '../../shared/ui/bouton';
import { BoutonGoogle } from '../../shared/ui/bouton-google';
import { Champ } from '../../shared/ui/champ';
import { Logo } from '../../shared/ui/logo';
import { CarrouselFond } from '../../shared/ui/carrousel-fond';
import { PHOTOS_CONNEXION } from '../../shared/photos-fond';
import { Icone } from '../../shared/ui/icone';
import {
  ArrowLeft, BellRing, Building2, CircleAlert, Eye, EyeOff, LockKeyhole, LogIn, Mail, ReceiptText, UserPlus,
} from 'lucide';

@Component({
  selector: 'shwo-connexion',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, BoutonGoogle, CarrouselFond, Champ, Logo, Icone, RouterLink],
  templateUrl: './connexion.html',
  styleUrl: './connexion.scss',
})
export class Connexion {
  /** L'adresse demandée avant d'être renvoyé ici (?retour=…), pour y revenir après la connexion. */
  readonly retour = input<string>();

  protected readonly icones = {
    alerte: CircleAlert, afficher: Eye, masquer: EyeOff, email: Mail, cadenas: LockKeyhole,
    entrer: LogIn, centre: Building2, retour: ArrowLeft,
  };

  protected readonly photos = PHOTOS_CONNEXION;

  /** Ce que Shwo fait pour un centre de langues, dit en une ligne chacun. */
  protected readonly atouts = [
    { icone: UserPlus, titre: 'Inscriptions rapides', detail: 'Un apprenant, sa langue, son niveau : inscrit en quelques minutes.' },
    { icone: ReceiptText, titre: 'Paiements et reçus', detail: 'Chaque paiement encaissé donne un reçu prêt à remettre.' },
    { icone: BellRing, titre: 'Impayés sous contrôle', detail: 'Les retards de paiement sont signalés automatiquement.' },
    { icone: Building2, titre: 'Un ou plusieurs sites, un seul outil', detail: 'Un accès par site, une vue d’ensemble pour la direction.' },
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

  /** Les centres entre lesquels choisir, pour qui travaille dans plusieurs, et comment entrer dans l'un d'eux. */
  protected readonly choix = signal<{ centres: CentreAuChoix[]; entrer: (centreId: string) => Promise<void> } | null>(null);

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

    const { email, motDePasse } = this.formulaire.getRawValue();
    await this.entrer(
      (centreId) => this.session.connecter(email.trim(), motDePasse, centreId),
      ({ status, title }) =>
        status === 401 ? 'E-mail ou mot de passe incorrect. Après 5 essais, le compte est bloqué 15 minutes.' : title,
    );
  }

  /** Réservé pour l'instant aux directeurs et aux secrétaires : l'API explique tout refus. */
  protected async seConnecterAvecGoogle(jetonGoogle: string): Promise<void> {
    await this.entrer(
      (centreId) => this.session.connecterAvecGoogle(jetonGoogle, centreId),
      ({ status, title, detail }) => (status === 401 || status === 403 ? (detail ?? title) : title),
    );
  }

  protected annulerChoix(): void {
    this.choix.set(null);
    this.erreur.set(null);
  }

  private async entrer(
    connecter: (centreId?: string) => Promise<void>,
    message: (probleme: Probleme) => string,
    centreId?: string,
  ): Promise<void> {
    this.erreur.set(null);
    this.envoi.set(true);
    try {
      await connecter(centreId);
      await this.router.navigateByUrl(this.retour() ?? '/');
    } catch (e) {
      const centres = lireCentresAuChoix(e);
      if (centres) {
        this.choix.set({ centres, entrer: (id) => this.entrer(connecter, message, id) });
      } else {
        // Un refus après le choix (jeton Google expiré, compte désactivé…) se lit sur le formulaire.
        this.choix.set(null);
        this.erreur.set(message(lireProbleme(e)));
      }
    } finally {
      this.envoi.set(false);
    }
  }
}
