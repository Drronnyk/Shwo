import { ChangeDetectionStrategy, Component, computed, inject, input, resource, viewChild } from '@angular/core';
import { Router } from '@angular/router';
import { CircleAlert, CircleCheck, Coins, LayoutGrid, Plus, RefreshCw, Rows3, TriangleAlert, UsersRound } from 'lucide';
import type { IconNode } from 'lucide';
import { LanguesApi } from '../../core/api/langues-api';
import { lireProbleme } from '../../core/api/problemes';
import { cequiManque, plageNiveaux, preparation } from '../../core/langues';
import { ApercuLangue, Langue, NiveauLangue, PreparationSite } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { formaterFcfa } from '../../shared/format/fcfa';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { Pastille } from '../../shared/ui/pastille';
import { BoiteLangue } from './boite-langue';
import { FicheLangue } from './fiche-langue';

type Vue = 'cartes' | 'tableau';

export type EtatLangue = 'prete' | 'a-completer' | 'fermee';

/** Une langue, telle que la liste l'affiche : ses chiffres et son état sur les sites regardés. */
export interface LigneLangue {
  langue: Langue;
  /** Les niveaux proposés sur au moins un des sites regardés ; tous ceux de la langue tant qu'elle n'est pas prête. */
  niveaux: NiveauLangue[];
  inscrits: number;
  encaisse: number;
  etat: EtatLangue;
  /** Ce qui manque, en une phrase, ou null si la langue est prête. */
  detail: string | null;
  sitesOuverts: number;
}

/**
 * L'état d'une langue sur les sites regardés (un seul, ou tous) :
 * - fermée : ouverte sur aucun d'eux ;
 * - à compléter : ouverte quelque part sans aucun prix, ou sans niveau ;
 * - prête : proposée à l'inscription partout où elle est ouverte.
 */
export function etatLangue(preparations: PreparationSite[]): { etat: EtatLangue; detail: string | null } {
  const ouvertes = preparations.filter((p) => p.ouverte);
  if (ouvertes.length === 0) {
    return { etat: 'fermee', detail: preparations.length === 1 ? 'Fermée sur ce site' : 'Ouverte sur aucun site' };
  }
  const incomplete = ouvertes.find((p) => !p.prete);
  return incomplete ? { etat: 'a-completer', detail: cequiManque(incomplete) } : { etat: 'prete', detail: null };
}

const LIBELLES_ETATS: Record<EtatLangue, string> = { prete: 'Prête', 'a-completer': 'À compléter', fermee: 'Fermée' };

/**
 * L'onglet Langues : les langues du centre en cartes ou en tableau, avec leurs inscrits, leurs encaissements
 * et ce qui leur manque pour être proposées à l'inscription. Un clic ouvre la fiche dans un panneau latéral.
 * Le directeur paramètre ; la secrétaire consulte son site. L'état (vue, site, langue ouverte) vit dans l'adresse.
 */
@Component({
  selector: 'shwo-liste-langues',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [BoiteLangue, Bouton, Chargement, FicheLangue, Icone, Montant, Pastille],
  templateUrl: './liste-langues.html',
  styleUrl: './liste-langues.scss',
})
export class ListeLangues {
  // Lus dans l'adresse (?vue=tableau&site=…&langue=…).
  readonly vue = input<string>();
  readonly site = input<string>();
  readonly langue = input<string>();

  private readonly api = inject(LanguesApi);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  private readonly boite = viewChild.required(BoiteLangue);

  protected readonly icones = {
    ajouter: Plus, actualiser: RefreshCw, cartes: LayoutGrid, tableau: Rows3, alerte: CircleAlert,
    inscrits: UsersRound, encaisse: Coins, prete: CircleCheck, aCompleter: TriangleAlert,
  };
  protected readonly libellesEtats = LIBELLES_ETATS;
  protected readonly plage = (l: LigneLangue) => plageNiveaux(l.niveaux);

  protected readonly estDirecteur = computed(() => this.session.utilisateur()?.role === 'Directeur');
  protected readonly vueDemandee = computed<Vue>(() => (this.vue() === 'tableau' ? 'tableau' : 'cartes'));

  /** Le directeur choisit un site ou tous ; la secrétaire voit toujours le sien. */
  protected readonly siteFiltre = computed<string | null>(() => {
    const impose = this.session.utilisateur()?.siteId;
    if (impose) {
      return impose;
    }
    const choix = this.site();
    return choix && this.referentiel.sites().some((s) => s.id === choix) ? choix : null;
  });

  protected readonly apercu = resource({
    params: () => ({ siteId: this.siteFiltre() }),
    loader: ({ params }) => this.api.apercu(params.siteId),
  });

  protected readonly erreur = computed(() => {
    const e = this.apercu.error();
    return e ? lireProbleme(e).title : null;
  });

  protected readonly lignes = computed<LigneLangue[]>(() => {
    const chiffres = new Map<string, ApercuLangue>((this.apercu.value() ?? []).map((a) => [a.langueId, a]));
    const siteFiltre = this.siteFiltre();
    const sites = siteFiltre ? [siteFiltre] : this.referentiel.sites().map((s) => s.id);
    return this.referentiel.langues().map((langue) => {
      const preparations = sites.map((s) => preparation(langue, this.referentiel.tarifs(), s));
      const proposes = new Set(preparations.filter((p) => p.ouverte).flatMap((p) => p.niveauxProposes));
      return {
        langue,
        niveaux: proposes.size > 0 ? langue.niveaux.filter((n) => proposes.has(n.niveau)) : langue.niveaux,
        inscrits: chiffres.get(langue.id)?.inscrits ?? 0,
        encaisse: chiffres.get(langue.id)?.encaisse ?? 0,
        ...etatLangue(preparations),
        sitesOuverts: preparations.filter((p) => p.ouverte).length,
      };
    });
  });

  protected readonly totaux = computed(() => {
    const l = this.lignes();
    return {
      langues: l.length,
      pretes: l.filter((x) => x.etat === 'prete').length,
      aCompleter: l.filter((x) => x.etat === 'a-completer').length,
      inscrits: l.reduce((t, x) => t + x.inscrits, 0),
      encaisse: l.reduce((t, x) => t + x.encaisse, 0),
    };
  });

  /** La plus grosse recette donne la pleine largeur de la jauge des cartes. */
  private readonly encaisseMax = computed(() => Math.max(1, ...this.lignes().map((l) => l.encaisse)));

  constructor() {
    void this.referentiel.recharger().catch(() => undefined);
  }

  protected part(ligne: LigneLangue): number {
    return (ligne.encaisse / this.encaisseMax()) * 100;
  }

  protected nombreSites(): number {
    return this.siteFiltre() ? 1 : this.referentiel.sites().length;
  }

  /** « Ouverte sur les 3 sites », « Ouverte sur 2 des 3 sites », ou, pour un seul site, « Proposée à l'inscription ». */
  protected ouverture(ligne: LigneLangue): string {
    const total = this.nombreSites();
    if (total <= 1) {
      return 'Proposée à l’inscription';
    }
    return ligne.sitesOuverts === total ? `Ouverte sur les ${total} sites` : `Ouverte sur ${ligne.sitesOuverts} des ${total} sites`;
  }

  protected fcfa(valeur: number): string {
    return formaterFcfa(valeur);
  }

  protected tonEtat(etat: EtatLangue): 'actif' | 'attente' | 'neutre' {
    return etat === 'prete' ? 'actif' : etat === 'a-completer' ? 'attente' : 'neutre';
  }

  protected changerDeVue(vue: Vue): void {
    this.naviguer({ vue: vue === 'cartes' ? null : vue });
  }

  protected choisirSite(evenement: Event): void {
    this.naviguer({ site: (evenement.target as HTMLSelectElement).value || null });
  }

  protected ouvrirFiche(id: string): void {
    this.naviguer({ langue: id });
  }

  protected fermerFiche(): void {
    this.naviguer({ langue: null });
  }

  protected ajouter(): void {
    this.boite().ouvrir();
  }

  protected modifier(langue: Langue): void {
    this.boite().ouvrir(langue);
  }

  protected async enregistree(id: string): Promise<void> {
    await this.referentiel.recharger();
    this.apercu.reload();
    this.ouvrirFiche(id);
  }

  protected actualiser(): void {
    void this.referentiel.recharger();
    this.apercu.reload();
  }

  private naviguer(parametres: Record<string, string | null>): void {
    void this.router.navigate([], { queryParams: parametres, queryParamsHandling: 'merge' });
  }
}
