import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CircleAlert, Plus, RefreshCw, Search } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { SessionsApi } from '../../core/api/sessions-api';
import { SessionFormation, TypeSession } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { Recherche } from '../../shared/format/recherche';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { comparerSessions, etatInscriptions, resumeEmploiDuTemps, resumePlaces } from './affichage';
import { FicheDeSession } from './fiche-session';
import { FormulaireSession } from './formulaire-session';

/**
 * L'onglet Sessions (directeur et secrétaire) : les cours et les préparations d'examen du site, une carte chacun,
 * avec leurs dates, leur créneau et leurs places. Un clic ouvre la fiche et ses inscrits.
 */
@Component({
  selector: 'shwo-liste-sessions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, FormsModule, Bouton, Icone, PanneauFiche, Pastille, FicheDeSession, FormulaireSession],
  templateUrl: './liste-sessions.html',
  styleUrl: './cartes.scss',
})
export class ListeSessions {
  private readonly api = inject(SessionsApi);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly siteCourant = inject(SiteCourant);
  protected readonly icones = { nouveau: Plus, actualiser: RefreshCw, alerte: CircleAlert, recherche: Search };
  protected readonly etat = etatInscriptions;
  protected readonly emploiDuTemps = resumeEmploiDuTemps;
  protected readonly places = resumePlaces;

  protected readonly recherche = signal('');
  protected readonly type = signal<TypeSession | ''>('');
  protected readonly voirTerminees = signal(false);

  protected readonly site = computed(() => this.referentiel.sites().find((s) => s.id === this.siteCourant.id()) ?? null);
  protected readonly sessions = resource({
    params: () => {
      const siteId = this.siteCourant.id();
      return siteId ? { siteId, terminees: this.voirTerminees() } : undefined;
    },
    loader: ({ params }) => this.api.lister(params.siteId, params.terminees),
  });
  protected readonly erreur = computed(() => {
    const erreur = this.sessions.error();
    return erreur ? lireProbleme(erreur).title : null;
  });
  private readonly toutes = computed(() => (this.sessions.hasValue() ? this.sessions.value() : []));

  protected readonly cartes = computed(() =>
    this.toutes()
      .filter((s) => !this.type() || s.type === this.type())
      .filter((s) => {
        const mots = [this.referentiel.nomFormation(s), this.referentiel.nomLangue(s.langueId), s.enseignant, s.creneau?.nom];
        return Recherche.correspond(mots.filter(Boolean).join(' '), '', '', this.recherche());
      })
      .sort(comparerSessions)
      .map((session) => ({ session, drapeau: this.referentiel.langue(session.langueId)?.drapeau ?? null })),
  );

  /** « 3 en cours, 2 à venir. » */
  protected readonly resume = computed(() => {
    const enCours = this.toutes().filter((s) => s.etat === 'EnCours').length;
    const aVenir = this.toutes().filter((s) => s.etat === 'AVenir').length;
    return `${enCours} en cours, ${aVenir} à venir.`;
  });

  protected readonly ouverte = signal<string | null>(null);
  protected readonly creation = signal(false);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected creee(session: SessionFormation): void {
    this.creation.set(false);
    this.sessions.reload();
    this.ouverte.set(session.id);
    this.notifications.afficher(`Session ${this.referentiel.nomFormation(session)} ouverte.`);
  }
}
