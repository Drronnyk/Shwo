import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CalendarDays, CircleAlert, Pencil, Plus, Power, Search } from 'lucide';
import { DatePipe } from '@angular/common';
import { ExamensApi } from '../../core/api/examens-api';
import { lireProbleme } from '../../core/api/problemes';
import { SessionsApi } from '../../core/api/sessions-api';
import { Examen, SessionFormation } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { Recherche } from '../../shared/format/recherche';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { comparerSessions, etatInscriptions, resumePlaces } from '../sessions/affichage';
import { FicheDeSession } from '../sessions/fiche-session';
import { FormulaireSession } from '../sessions/formulaire-session';
import { FormulaireExamen } from './formulaire-examen';

/** Ce qui est ouvert dans le volet de droite, une seule chose à la fois. */
type Volet =
  | { nom: 'examen' | 'edition' | 'preparation'; examenId: string }
  | { nom: 'session'; sessionId: string }
  | { nom: 'nouveau' };

/**
 * L'onglet « Certifications et examens » : les examens que le centre prépare, rangés par langue, et leurs sessions
 * de préparation dans le site où l'on travaille. Le directeur tient le catalogue ; le secrétariat ouvre des préparations.
 */
@Component({
  selector: 'shwo-liste-examens',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, DatePipe, FicheDeSession, FormsModule, FormulaireExamen, FormulaireSession, Icone, PanneauFiche, Pastille],
  templateUrl: './liste-examens.html',
  styleUrls: ['../sessions/cartes.scss', './liste-examens.scss'],
})
export class ListeExamens {
  private readonly api = inject(ExamensApi);
  private readonly sessionsApi = inject(SessionsApi);
  private readonly notifications = inject(Notifications);
  private readonly connexion = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  protected readonly siteCourant = inject(SiteCourant);
  protected readonly icones = { nouveau: Plus, alerte: CircleAlert, recherche: Search, modifier: Pencil, etat: Power, session: CalendarDays };
  protected readonly etat = etatInscriptions;
  protected readonly places = resumePlaces;

  protected readonly estDirecteur = computed(() => this.connexion.utilisateur()?.role === 'Directeur');
  protected readonly site = computed(() => this.referentiel.sites().find((s) => s.id === this.siteCourant.id()) ?? null);

  protected readonly examens = resource({ loader: () => this.api.lister() });
  protected readonly sessions = resource({
    params: () => this.siteCourant.id() ?? undefined,
    loader: ({ params }) => this.sessionsApi.lister(params),
  });
  private readonly echec = signal<string | null>(null);
  protected readonly erreur = computed(() => {
    const chargement = this.examens.error() ?? this.sessions.error();
    return this.echec() ?? (chargement ? lireProbleme(chargement).title : null);
  });
  private readonly tous = computed(() => (this.examens.hasValue() ? this.examens.value() : []));

  protected readonly recherche = signal('');
  protected readonly voirRetires = signal(false);
  protected readonly retires = computed(() => this.tous().filter((e) => !e.actif).length);

  /** Les préparations à venir et en cours de chaque examen, dans ce site. */
  private readonly preparations = computed(() => {
    const parExamen = new Map<string, SessionFormation[]>();
    for (const s of this.sessions.hasValue() ? [...this.sessions.value()].sort(comparerSessions) : []) {
      if (s.examenId) {
        parExamen.set(s.examenId, [...(parExamen.get(s.examenId) ?? []), s]);
      }
    }
    return parExamen;
  });

  /** Une rubrique par langue, dans l'ordre alphabétique ; les examens du plus petit niveau au plus grand. */
  protected readonly rubriques = computed(() => {
    const affiches = this.tous().filter(
      (e) =>
        (this.voirRetires() || e.actif) &&
        Recherche.correspond(`${e.nom} ${e.organisme ?? ''} ${this.referentiel.nomLangue(e.langueId)}`, '', '', this.recherche()),
    );
    return [...new Set(affiches.map((e) => e.langueId))]
      .map((langueId) => ({
        langueId,
        nom: this.referentiel.nomLangue(langueId),
        drapeau: this.referentiel.langue(langueId)?.drapeau ?? null,
        examens: affiches
          .filter((e) => e.langueId === langueId)
          .sort((a, b) => a.niveau.localeCompare(b.niveau) || a.nom.localeCompare(b.nom, 'fr')),
      }))
      .sort((a, b) => a.nom.localeCompare(b.nom, 'fr'));
  });

  protected readonly volet = signal<Volet | null>(null);
  protected readonly envoi = signal(false);
  protected readonly examenOuvert = computed(() => {
    const v = this.volet();
    return v && 'examenId' in v ? this.tous().find((e) => e.id === v.examenId) ?? null : null;
  });
  protected readonly sessionOuverte = computed(() => {
    const v = this.volet();
    return v?.nom === 'session' ? v.sessionId : null;
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected preparationsDe(examen: Examen): SessionFormation[] {
    return this.preparations().get(examen.id) ?? [];
  }

  protected resumePreparations(examen: Examen): string {
    const n = this.preparationsDe(examen).length;
    return n === 0 ? 'Aucune préparation ouverte' : n === 1 ? '1 préparation ouverte' : `${n} préparations ouvertes`;
  }

  protected ouvrir(examen: Examen): void {
    this.echec.set(null);
    this.volet.set({ nom: 'examen', examenId: examen.id });
  }

  protected enregistre(examen: Examen): void {
    this.remplacer(examen);
    this.ouvrir(examen);
    this.notifications.afficher(`« ${examen.nom} » enregistré au catalogue.`);
  }

  protected preparationOuverte(session: SessionFormation): void {
    this.sessions.reload();
    this.volet.set({ nom: 'session', sessionId: session.id });
    this.notifications.afficher(`Préparation à « ${session.examen} » ouverte.`);
  }

  protected async changerCatalogue(examen: Examen): Promise<void> {
    this.envoi.set(true);
    this.echec.set(null);
    try {
      const apres = await (examen.actif ? this.api.retirer(examen.id) : this.api.remettre(examen.id));
      this.remplacer(apres);
      this.notifications.afficher(apres.actif ? `« ${apres.nom} » est de nouveau au catalogue.` : `« ${apres.nom} » est retiré du catalogue.`);
    } catch (e) {
      const probleme = lireProbleme(e);
      this.echec.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  /** La réponse de l'API remplace l'ancienne version, sans tout recharger. */
  private remplacer(examen: Examen): void {
    this.examens.set([...this.tous().filter((e) => e.id !== examen.id), examen]);
  }
}
