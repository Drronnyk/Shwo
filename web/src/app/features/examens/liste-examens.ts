import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  Award, CalendarCheck, CalendarDays, CalendarX, CircleAlert, Eye, Pencil, Plus, Power, RefreshCw, RotateCcw, Search,
} from 'lucide';
import type { IconNode } from 'lucide';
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
import { BoutonFiltres } from '../../shared/ui/bouton-filtres';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { PhotoFiche } from '../../shared/ui/photo-fiche';
import { MenuLigne } from '../../shared/ui/menu-ligne';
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

/** Ce que l'on regarde : une vue par indicateur. */
type Vue = 'AuCatalogue' | 'EnPreparation' | 'SansPreparation' | 'Retires';

const INDICATEURS: { vue: Vue; libelle: string; icone: IconNode; ton: 'neutre' | 'vert' | 'ocre' }[] = [
  { vue: 'AuCatalogue', libelle: 'Au catalogue', icone: Award, ton: 'neutre' },
  { vue: 'EnPreparation', libelle: 'En préparation', icone: CalendarCheck, ton: 'vert' },
  { vue: 'SansPreparation', libelle: 'Sans préparation', icone: CalendarX, ton: 'ocre' },
  { vue: 'Retires', libelle: 'Retirés', icone: Power, ton: 'neutre' },
];

/**
 * L'onglet « Certifications et examens » : les examens que le centre prépare, sur le modèle des autres listes, et leurs
 * sessions de préparation dans le site où l'on travaille. Le directeur tient le catalogue ; le secrétariat ouvre des préparations.
 */
@Component({
  selector: 'shwo-liste-examens',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, BoutonFiltres, Chargement, DatePipe, FicheDeSession, FormsModule, FormulaireExamen, FormulaireSession, Icone, MenuLigne, PanneauFiche, Pastille, PhotoFiche],
  templateUrl: './liste-examens.html',
  styleUrl: './liste-examens.scss',
})
export class ListeExamens {
  private readonly api = inject(ExamensApi);
  private readonly sessionsApi = inject(SessionsApi);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  private readonly connexion = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  protected readonly siteCourant = inject(SiteCourant);
  protected readonly icones = {
    nouveau: Plus, actualiser: RefreshCw, alerte: CircleAlert, recherche: Search, reinitialiser: RotateCcw, voir: Eye, modifier: Pencil,
    etat: Power, session: CalendarDays,
  };
  protected readonly indicateurs = INDICATEURS;
  protected readonly vues = INDICATEURS;
  protected readonly etat = etatInscriptions;
  protected readonly places = resumePlaces;

  protected readonly estDirecteur = computed(() => this.connexion.utilisateur()?.role === 'Directeur');
  protected readonly site = computed(() => this.referentiel.sites().find((s) => s.id === this.siteCourant.id()) ?? null);

  protected readonly examens = resource({ loader: () => this.api.lister() });
  protected readonly sessions = resource({
    params: () => this.siteCourant.id() ?? undefined,
    loader: ({ params }) => this.sessionsApi.lister(params),
  });
  protected readonly erreur = computed(() => {
    const chargement = this.examens.error() ?? this.sessions.error();
    return chargement ? lireProbleme(chargement).title : null;
  });
  private readonly tous = computed(() => (this.examens.hasValue() ? this.examens.value() : []));

  protected readonly recherche = signal('');
  protected readonly langue = signal('');
  /** Vide : tous les examens au catalogue. */
  protected readonly vue = signal<Vue | ''>('');
  protected readonly filtresActifs = computed(() => !!this.recherche().trim() || !!this.langue() || !!this.vue());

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

  /** Rangés par langue, puis du plus petit niveau au plus grand. */
  protected readonly lignes = computed(() => {
    const vue = this.vue();
    return this.tous()
      .filter((e) => (vue ? this.dansLaVue(vue, e) : e.actif))
      .filter((e) => !this.langue() || e.langueId === this.langue())
      .map((examen) => ({
        examen,
        langue: this.referentiel.nomLangue(examen.langueId),
        drapeau: this.referentiel.langue(examen.langueId)?.drapeau ?? null,
        preparations: this.preparationsDe(examen).length,
      }))
      .filter((l) => Recherche.correspond(`${l.examen.nom} ${l.examen.organisme ?? ''} ${l.langue}`, '', '', this.recherche()))
      .sort((a, b) =>
        a.langue.localeCompare(b.langue, 'fr')
        || a.examen.niveau.localeCompare(b.examen.niveau)
        || a.examen.nom.localeCompare(b.examen.nom, 'fr'));
  });

  protected readonly volet = signal<Volet | null>(null);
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

  /** Le chiffre d'un indicateur : celui du catalogue entier, quels que soient les filtres. */
  protected nombre(vue: Vue): number {
    return this.tous().filter((e) => this.dansLaVue(vue, e)).length;
  }

  private dansLaVue(vue: Vue, examen: Examen): boolean {
    if (vue === 'Retires' || !examen.actif) {
      return vue === 'Retires' && !examen.actif;
    }
    return vue === 'AuCatalogue' || this.preparationsDe(examen).length > 0 === (vue === 'EnPreparation');
  }

  protected reinitialiser(): void {
    this.recherche.set('');
    this.langue.set('');
    this.vue.set('');
  }

  protected actualiser(): void {
    this.examens.reload();
    this.sessions.reload();
  }

  protected ouvrir(examen: Examen): void {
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

  protected async changerCatalogue({ id, nom, actif }: Examen): Promise<void> {
    await this.confirmation.demander({
      operation: actif ? `retirer « ${nom} » du catalogue` : `remettre « ${nom} » au catalogue`,
      consequence: actif ? 'Plus de nouvelle préparation ; celles en cours continuent.' : undefined,
      bouton: actif ? 'Retirer' : 'Remettre',
      danger: actif,
      faire: async () => {
        this.remplacer(await (actif ? this.api.retirer(id) : this.api.remettre(id)));
        this.notifications.afficher(actif ? `« ${nom} » est retiré du catalogue.` : `« ${nom} » est de nouveau au catalogue.`);
      },
    });
  }

  /** La réponse de l'API remplace l'ancienne version, sans tout recharger. */
  private remplacer(examen: Examen): void {
    this.examens.set([...this.tous().filter((e) => e.id !== examen.id), examen]);
  }
}
