import { ChangeDetectionStrategy, Component, inject, input, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Session } from '../../core/session';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { MotifNdop } from '../../shared/ui/motif-ndop';

@Component({
  selector: 'shwo-connexion',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, Bouton, Champ, MotifNdop],
  templateUrl: './connexion.html',
  styleUrl: './connexion.scss',
})
export class Connexion {
  /** L'adresse demandée avant d'être renvoyé ici (?retour=…), pour y revenir après la connexion. */
  readonly retour = input<string>();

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
      this.erreur.set(
        e instanceof HttpErrorResponse && e.status === 401
          ? 'E-mail ou mot de passe incorrect. Après 5 essais, le compte est bloqué 15 minutes.'
          : "Le serveur Shwo ne répond pas. Vérifiez que l'API est démarrée, puis réessayez.",
      );
    } finally {
      this.envoi.set(false);
    }
  }
}
