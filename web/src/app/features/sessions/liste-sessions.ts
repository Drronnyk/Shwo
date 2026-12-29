import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  CalendarClock, CalendarDays, CircleAlert, Eye, LockOpen, Pencil, Plus, RefreshCw, RotateCcw, Search, UsersRound,
} from 'lucide';
import type { IconNode } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { SessionsApi } from '../../core/api/sessions-api';
import { EtatSession, SessionFormation, TypeSession } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { Recherche } from '../../shared/format/recherche';
import { Bouton } from '../../shared/ui/bouton';
import { BoutonFiltres } from '../../shared/ui/bouton-filtres';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { comparerSessions, estComplete, etatInscriptions, heuresCreneau, resumeFermetures, resumeJours } from './affichage';
import { FicheDeSession } from './fiche-session';
import { FormulaireSession } from './formulaire-session';

/** Ce que l'on regarde : une vue par indicateur, plus les terminées. */
type Vue = 'EnCours' | 'AVenir' | 'Ouvertes' | 'Completes' | 'Terminees';

const DANS_LA_VUE: Record<Vue, (s: SessionFormation) => boolean> = {
  EnCours: (s) => s.etat === 'EnCours',
  AVenir: (s) => s.etat === 'AVenir',
  Ouvertes: (s) => s.etat !== 'Terminee' && etatInscriptions(s).ton === 'actif',
  Completes: (s) => s.etat !== 'Terminee' && estComplete(s),
  Terminees: (s) => s.etat === 'Terminee',
};

const INDICATEURS: { vue: Vue; libelle: string; icone: IconNode; ton: 'neutre' | 'vert' | 'rouge' }[] = [
  { vue: 'EnCours', libelle: 'En cours', icone: CalendarDays, ton: 'neutre' },
  { vue: 'AVenir', libelle: 'À venir', icone: CalendarClock, ton: 'neutre' },
  { vue: 'Ouvertes', libelle: 'Inscriptions ouvertes', icone: LockOpen, ton: 'vert' },
  { vue: 'Completes', libelle: 'Complètes', icone: UsersRound, ton: 'rouge' },
];

const LIBELLES_ETATS: Record<EtatSession, string> = { EnCours: 'En cours', AVenir: 'À venir', Terminee: 'Terminée' };

/**
 * L'onglet Sessions (directeur et secrétaire) : les cours et les préparations d'examen du site, sur le modèle des
 * autres listes (indicateurs, filtres, tableau, menu ⋮). Un clic sur le nom ouvre la fiche et ses inscrits.
 */
@Component({
  selector: 'shwo-liste-sessions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, DatePipe, FormsModule, Bouton, BoutonFiltres, Icone, MenuLigne, PanneauFiche, Pastille, FicheDeSession, FormulaireSession],
  templateUrl: './liste-sessions.html',
  styles: `.places { min-width: 5rem; }`,
})
export class ListeSessions {
  private readonly api = inject(SessionsApi);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly siteCourant = inject(SiteCourant);
  protected readonly icones = {
    nouveau: Plus, actualiser: RefreshCw, alerte: CircleAlert, recherche: Search, reinitialiser: RotateCcw, voir: Eye, modifier: Pencil,
  };
  protected readonly indicateurs = INDICATEURS;
  protected readonly vues: { vue: Vue; libelle: string }[] = [...INDICATEURS, { vue: 'Terminees', libelle: 'Terminées' }];
  protected readonly libellesEtats = LIBELLES_ETATS;
  protected readonly heures = heuresCreneau;
  protected readonly jours = resumeJours;
  protected readonly fermetures = resumeFermetures;

  protected readonly recherche = signal('');
  protected readonly type = signal<TypeSession | ''>('');
  protected readonly langue = signal('');
  /** Vide : en cours et à venir. */
  protected readonly vue = signal<Vue | ''>('');
  protected readonly filtresActifs = computed(() => !!this.recherche().trim() || !!this.type() || !!this.langue() || !!this.vue());

  protected readonly site = computed(() => this.referentiel.sites().find((s) => s.id === this.siteCourant.id()) ?? null);
  private readonly avecTerminees = computed(() => this.vue() === 'Terminees');
  protected readonly sessions = resource({
    params: () => {
      const siteId = this.siteCourant.id();
      return siteId ? { siteId, terminees: this.avecTerminees() } : undefined;
    },
    loader: ({ params }) => this.api.lister(params.siteId, params.terminees),
  });
  protected readonly erreur = computed(() => {
    const erreur = this.sessions.error();
    return erreur ? lireProbleme(erreur).title : null;
  });
  private readonly toutes = computed(() => (this.sessions.hasValue() ? this.sessions.value() : []));

  protected readonly lignes = computed(() => {
    const vue = this.vue();
    return this.toutes()
      .filter((s) => (vue ? DANS_LA_VUE[vue](s) : s.etat !== 'Terminee'))
      .filter((s) => (!this.type() || s.type === this.type()) && (!this.langue() || s.langueId === this.langue()))
      .filter((s) => {
        const mots = [this.referentiel.nomFormation(s), this.referentiel.nomLangue(s.langueId), s.enseignant, s.creneau?.nom];
        return Recherche.correspond(mots.filter(Boolean).join(' '), '', '', this.recherche());
      })
      .sort(comparerSessions)
      .map((session) => ({
        session,
        etat: etatInscriptions(session),
        drapeau: this.referentiel.langue(session.langueId)?.drapeau ?? null,
      }));
  });

  protected readonly ouverte = signal<string | null>(null);
  protected readonly edition = signal(false);
  protected readonly creation = signal(false);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  /** Le chiffre d'un indicateur : celui du site entier, quels que soient les filtres. */
  protected nombre(vue: Vue): number {
    return this.toutes().filter(DANS_LA_VUE[vue]).length;
  }

  protected reinitialiser(): void {
    this.recherche.set('');
    this.type.set('');
    this.langue.set('');
    this.vue.set('');
  }

  protected voir(id: string, edition = false): void {
    this.edition.set(edition);
    this.ouverte.set(id);
  }

  protected creee(session: SessionFormation): void {
    this.creation.set(false);
    this.sessions.reload();
    this.voir(session.id);
    this.notifications.afficher(`Session ${this.referentiel.nomFormation(session)} ouverte.`);
  }
}
