import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Circle, CircleAlert, CircleCheck } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { Notifications } from '../../core/notifications';
import { Session } from '../../core/session';
import { motDePasseConforme, reglesMotDePasse } from '../../shared/format/mot-de-passe';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { SaisieSecrete } from '../../shared/ui/saisie-secrete';

/** La même limite que le serveur. */
const LONGUEUR_MAX_NOM = 80;

/** « Mon compte » : chacun corrige son propre nom et change son propre mot de passe, sans passer par le directeur. */
@Component({
  selector: 'shwo-mon-compte',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Champ, FormsModule, Icone, SaisieSecrete],
  templateUrl: './mon-compte.html',
  styleUrl: './mon-compte.scss',
})
export class MonCompte {
  private readonly session = inject(Session);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { alerte: CircleAlert, regleOk: CircleCheck, regleAttente: Circle };
  protected readonly longueurMaxNom = LONGUEUR_MAX_NOM;
  protected readonly email = computed(() => this.session.utilisateur()?.email ?? '');

  // ─── Le nom ──────────────────────────────────────────────────────────
  private readonly depart = computed(() => {
    const u = this.session.utilisateur();
    const prenom = u?.prenom ?? '';
    // Le jeton porte le nom complet : « Awa Ngo » sans « Awa » donne « Ngo ».
    return { prenom, nom: (u?.nom ?? '').slice(prenom.length).trim() };
  });
  protected readonly prenom = signal(this.depart().prenom);
  protected readonly nom = signal(this.depart().nom);
  protected readonly nomModifie = computed(
    () => this.prenom().trim() !== this.depart().prenom || this.nom().trim() !== this.depart().nom,
  );
  protected readonly nomTente = signal(false);
  protected readonly envoiNom = signal(false);
  protected readonly erreurNom = signal<string | null>(null);

  // ─── Le mot de passe ─────────────────────────────────────────────────
  protected readonly ancien = signal('');
  protected readonly nouveau = signal('');
  protected readonly confirmation = signal('');
  protected readonly regles = computed(() => reglesMotDePasse(this.nouveau()));
  protected readonly motDePasseTente = signal(false);
  protected readonly envoiMotDePasse = signal(false);
  protected readonly erreurMotDePasse = signal<string | null>(null);

  protected readonly manqueAncien = computed(() => (this.ancien() ? null : 'Saisissez votre mot de passe actuel.'));
  protected readonly manqueNouveau = computed(() =>
    motDePasseConforme(this.nouveau()) ? null : 'Le mot de passe ne respecte pas encore toutes les règles.',
  );
  protected readonly manqueConfirmation = computed(() => {
    if (!this.confirmation()) {
      return 'Saisissez une seconde fois le mot de passe.';
    }
    return this.confirmation() === this.nouveau() ? null : 'Les deux mots de passe ne sont pas identiques.';
  });

  protected async enregistrerNom(): Promise<void> {
    this.nomTente.set(true);
    if (!this.prenom().trim() || !this.nom().trim()) {
      return;
    }
    await this.envoyer(this.envoiNom, this.erreurNom, async () => {
      await this.session.changerNom(this.prenom().trim(), this.nom().trim());
      this.prenom.set(this.depart().prenom);
      this.nom.set(this.depart().nom);
      this.notifications.afficher('Votre nom est enregistré.');
    });
  }

  protected async enregistrerMotDePasse(): Promise<void> {
    this.motDePasseTente.set(true);
    if (this.manqueAncien() || this.manqueNouveau() || this.manqueConfirmation()) {
      return;
    }
    await this.envoyer(this.envoiMotDePasse, this.erreurMotDePasse, async () => {
      await this.session.changerMotDePasse(this.ancien(), this.nouveau());
      this.ancien.set('');
      this.nouveau.set('');
      this.confirmation.set('');
      this.motDePasseTente.set(false);
      this.notifications.afficher('Mot de passe changé. Vos autres appareils sont déconnectés.');
    });
  }

  private async envoyer(
    envoi: { set(v: boolean): void }, erreur: { set(v: string | null): void }, faire: () => Promise<void>,
  ): Promise<void> {
    erreur.set(null);
    envoi.set(true);
    try {
      await faire();
    } catch (e) {
      const probleme = lireProbleme(e);
      erreur.set(probleme.detail ?? probleme.title);
    } finally {
      envoi.set(false);
    }
  }
}
