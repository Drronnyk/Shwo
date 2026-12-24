import { ChangeDetectionStrategy, Component, computed, inject, input, output, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CircleAlert } from 'lucide';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { SessionsApi } from '../../core/api/sessions-api';
import { Inscription, SessionFormation } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { estComplete, resumeEmploiDuTemps } from '../sessions/affichage';
import { ChoixSession } from '../sessions/choix-session';

/** Le délai des retardataires ne joue pas : l'apprenant suit déjà ce cours. */
const refusDeChangement = (s: SessionFormation): string | null =>
  s.inscriptionsFermees ? 'Les inscriptions à cette session sont fermées.' : estComplete(s) ? 'Cette session est complète.' : null;

/** Passer du matin au soir : les autres sessions du même cours, dans le même site et aux mêmes dates. */
@Component({
  selector: 'shwo-changement-creneau',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ActionsPanneau, Bouton, Chargement, ChoixSession, FormsModule, Icone],
  template: `
    <ng-template shwoActionsPanneau>
      <button shwoBouton variante="secondaire" type="button" (click)="annuler.emit()">Annuler</button>
      <button shwoBouton type="submit" form="changement-creneau" [chargement]="envoi()" [desactive]="choisie() === null">Changer de créneau</button>
    </ng-template>

    <form id="changement-creneau" class="formulaire" (ngSubmit)="changer()">
      @if (erreur(); as message) {
        <p class="etat etat--erreur" role="alert">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>{{ message }}</span>
        </p>
      }
      <p class="formulaire__aide">
        Créneau actuel : {{ emploiDuTemps(actuelle()) ?? 'à fixer' }}
      </p>
      @if (candidates().length > 0) {
        <shwo-choix-session [sessions]="candidates()" legende="Nouveau créneau" [refus]="refus" [(choisie)]="choisie" />
      } @else if (sessions.hasValue()) {
        <p class="etat etat--attention">
          <shwo-icone [icone]="icones.alerte" taille="1.15em" />
          <span>Aucun autre créneau pour ce cours à ces dates.</span>
        </p>
      } @else if (sessions.isLoading()) {
        <shwo-chargement forme="ligne" libelle="Chargement des créneaux…" />
      }
    </form>
  `,
})
export class ChangementCreneau {
  readonly inscriptionId = input.required<string>();
  readonly actuelle = input.required<SessionFormation>();
  /** Le dossier, dans sa nouvelle session. */
  readonly modifie = output<Inscription>();
  readonly annuler = output<void>();

  private readonly api = inject(InscriptionsApi);
  private readonly sessionsApi = inject(SessionsApi);
  private readonly notifications = inject(Notifications);
  protected readonly icones = { alerte: CircleAlert };
  protected readonly emploiDuTemps = resumeEmploiDuTemps;
  protected readonly refus = refusDeChangement;

  protected readonly sessions = resource({
    params: () => this.actuelle().siteId,
    loader: ({ params }) => this.sessionsApi.lister(params),
  });
  protected readonly candidates = computed(() => {
    const a = this.actuelle();
    return (this.sessions.hasValue() ? this.sessions.value() : []).filter(
      (s) =>
        s.id !== a.id && s.type === a.type && s.langueId === a.langueId && s.niveau === a.niveau && s.examenId === a.examenId &&
        s.dateDebut === a.dateDebut && s.dateFin === a.dateFin,
    );
  });

  protected readonly choisie = signal<string | null>(null);
  protected readonly envoi = signal(false);
  private readonly echec = signal<string | null>(null);
  protected readonly erreur = computed(() => {
    const chargement = this.sessions.error();
    return this.echec() ?? (chargement ? lireProbleme(chargement).title : null);
  });

  protected async changer(): Promise<void> {
    const sessionId = this.choisie();
    if (!sessionId) {
      return;
    }
    this.envoi.set(true);
    this.echec.set(null);
    try {
      const inscription = await this.api.changerCreneau(this.inscriptionId(), sessionId);
      this.notifications.afficher('Créneau changé. Les paiements et les échéances restent les mêmes.');
      this.modifie.emit(inscription);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.echec.set(probleme.detail ?? probleme.title);
      this.sessions.reload();
    } finally {
      this.envoi.set(false);
    }
  }
}
