import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { CircleAlert, Pause, Play, Plus } from 'lucide';
import { PlateformeApi } from '../../core/api/centre-api';
import { lireProbleme } from '../../core/api/problemes';
import { Session } from '../../core/session';
import { CentrePlateforme } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Pastille } from '../../shared/ui/pastille';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';

/** La même règle que le serveur pour un mot de passe : 10 caractères au moins. */
export const LONGUEUR_MIN_MOT_DE_PASSE = 10;

/**
 * L'onglet Centres de l'administrateur de la plateforme : les centres de langues clients de Shwo.
 * Il en voit la taille et l'état, jamais les données. Il peut ouvrir un centre (avec son premier
 * directeur), le suspendre ou le réactiver.
 */
@Component({
  selector: 'shwo-centres-plateforme',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Champ, Chargement, DatePipe, Icone, PanneauFiche, Pastille, ReactiveFormsModule, SuiviSaisie],
  templateUrl: './centres.html',
  styleUrl: './centres.scss',
})
export class CentresPlateforme implements OnInit {
  private readonly api = inject(PlateformeApi);
  private readonly notifications = inject(Notifications);
  private readonly session = inject(Session);
  protected readonly icones = { alerte: CircleAlert, ajouter: Plus, suspendre: Pause, reactiver: Play };
  protected readonly longueurMin = LONGUEUR_MIN_MOT_DE_PASSE;

  protected readonly centres = signal<CentrePlateforme[]>([]);
  protected readonly chargement = signal(true);
  protected readonly echecChargement = signal<string | null>(null);
  protected readonly actifs = computed(() => this.centres().filter((c) => c.actif).length);

  /** Le centre de l'administrateur : il ne peut pas le suspendre, il s'en couperait lui-même. */
  protected readonly monCentre = computed(() => this.session.utilisateur()?.centreId ?? null);

  /** Le centre dont l'état est en train de changer, pour n'occuper que son bouton. */
  protected readonly enCours = signal<string | null>(null);
  protected readonly erreurEtat = signal<string | null>(null);

  protected readonly formulaireOuvert = signal(false);
  protected readonly tentee = signal(false);
  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    nomCentre: ['', [Validators.required, Validators.maxLength(100)]],
    emailDirecteur: ['', [Validators.required, Validators.email, Validators.maxLength(254)]],
    motDePasseDirecteur: ['', [Validators.required, Validators.minLength(LONGUEUR_MIN_MOT_DE_PASSE)]],
  });

  async ngOnInit(): Promise<void> {
    await this.charger();
  }

  protected erreurChamp(nom: 'nomCentre' | 'emailDirecteur' | 'motDePasseDirecteur'): string | null {
    const champ = this.formulaire.controls[nom];
    if (!(this.tentee() || champ.touched) || champ.valid) {
      return null;
    }
    return {
      nomCentre: champ.hasError('required') ? 'Saisissez le nom du centre.' : 'Le nom ne peut pas dépasser 100 caractères.',
      emailDirecteur: champ.hasError('required')
        ? 'Saisissez l’adresse e-mail du directeur : c’est son identifiant de connexion.'
        : 'Cette adresse e-mail n’est pas valide.',
      motDePasseDirecteur: `Le mot de passe provisoire doit compter au moins ${LONGUEUR_MIN_MOT_DE_PASSE} caractères.`,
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
      await this.api.creer({
        nomCentre: v.nomCentre.trim(),
        emailDirecteur: v.emailDirecteur.trim(),
        motDePasseDirecteur: v.motDePasseDirecteur,
      });
      this.notifications.afficher(
        `Centre « ${v.nomCentre.trim()} » ouvert. Transmettez au directeur son e-mail et son mot de passe provisoire.`,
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

  protected async changerEtat(centre: CentrePlateforme): Promise<void> {
    this.erreurEtat.set(null);
    this.enCours.set(centre.id);
    try {
      const apres = centre.actif ? await this.api.suspendre(centre.id) : await this.api.reactiver(centre.id);
      this.centres.update((liste) => liste.map((c) => (c.id === apres.id ? apres : c)));
      this.notifications.afficher(
        apres.actif
          ? `« ${apres.nom} » est réactivé : ses comptes retrouvent l’accès.`
          : `« ${apres.nom} » est suspendu : ses comptes ne peuvent plus se connecter. Ses données restent.`,
      );
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreurEtat.set(probleme.detail ?? probleme.title);
    } finally {
      this.enCours.set(null);
    }
  }

  private async charger(): Promise<void> {
    try {
      this.centres.set(await this.api.lister());
      this.echecChargement.set(null);
    } catch (e) {
      this.echecChargement.set(lireProbleme(e).title);
    } finally {
      this.chargement.set(false);
    }
  }
}
