import {
  ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, resource, signal,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import {
  Calculator, ChevronLeft, ChevronRight, CircleAlert, Eye, FolderOpen, HandCoins, Phone, Printer, RefreshCw, RotateCcw, Search,
} from 'lucide';
import { EncaissementsApi } from '../../core/api/encaissements-api';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { NIVEAUX } from '../../core/langues';
import { Niveau } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { libelleMode } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { BoutonFiltres } from '../../shared/ui/bouton-filtres';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { Montant } from '../../shared/ui/montant';
import { Visage } from '../../shared/ui/visage';
import { pagesAffichees, plageAffichee } from '../apprenants/pagination';
import { AssistantEncaissement } from './assistant-encaissement';
import { estVente, libelleVente, lienRecu } from './lien-recu';
import { ClePeriode, PERIODES, bornesPeriode } from './periodes';

const TAILLES = [15, 25, 50] as const;
const DELAI_DE_FRAPPE = 300;

/**
 * L'onglet Encaissements : chaque paiement reçu, comme une ligne de caisse, du plus récent au plus ancien.
 * Recherche par nom ou téléphone, filtres période, langue et niveau, pages de 15, 25 ou 50 lignes.
 * Tout l'état vit dans l'adresse, comme pour les apprenants : Retour, favori et lien partagé retrouvent la même liste.
 * « Faire un encaissement » ouvre l'assistant dans le volet de droite.
 */
@Component({
  selector: 'shwo-liste-encaissements',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, DatePipe, RouterLink, TelephonePipe, Bouton, BoutonFiltres, Icone, MenuLigne, Montant, AssistantEncaissement, Visage],
  templateUrl: './liste-encaissements.html',
  styleUrl: './liste-encaissements.scss',
})
export class ListeEncaissements implements OnInit {
  // Lus dans l'adresse (?q=…&periode=mois&page=2…).
  readonly q = input<string>();
  readonly periode = input<string>();
  readonly du = input<string>();
  readonly au = input<string>();
  readonly langue = input<string>();
  readonly niveau = input<string>();
  readonly page = input<string>();
  readonly taille = input<string>();

  private readonly api = inject(EncaissementsApi);
  private readonly router = inject(Router);
  private readonly fiche = inject(FicheOuverte);
  private readonly site = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = {
    caisse: Calculator, recherche: Search, encaisser: HandCoins, actualiser: RefreshCw, reinitialiser: RotateCcw, telephone: Phone,
    precedent: ChevronLeft, suivant: ChevronRight, alerte: CircleAlert, voir: Eye, dossier: FolderOpen, recu: Printer,
  };
  protected readonly tailles = TAILLES;
  protected readonly periodes = PERIODES;
  protected readonly libelleMode = libelleMode;
  protected readonly estVente = estVente;
  protected readonly libelleVente = libelleVente;
  protected readonly lienRecu = lienRecu;

  protected readonly siteId = computed(() => this.site.id());
  protected readonly nomDuSite = computed(() => {
    const id = this.site.id();
    return id ? this.referentiel.nomSite(id) : '';
  });

  // Les valeurs de l'adresse, nettoyées : une valeur inconnue revient à la valeur par défaut.
  protected readonly pageDemandee = computed(() => Math.max(1, Number.parseInt(this.page() ?? '1', 10) || 1));
  protected readonly tailleDemandee = computed(() => {
    const t = Number.parseInt(this.taille() ?? '', 10);
    return (TAILLES as readonly number[]).includes(t) ? t : TAILLES[0];
  });
  protected readonly periodeDemandee = computed<ClePeriode>(() =>
    PERIODES.some((p) => p.cle === this.periode()) ? (this.periode() as ClePeriode) : 'tout',
  );
  protected readonly niveauDemande = computed<Niveau | null>(() =>
    (NIVEAUX as readonly string[]).includes(this.niveau() ?? '') ? (this.niveau() as Niveau) : null,
  );
  /** Les niveaux proposés par la langue choisie ; sans langue, les six niveaux. */
  protected readonly niveauxProposes = computed(() => {
    const langue = this.langue() ? this.referentiel.langue(this.langue()!) : undefined;
    return langue ? langue.niveaux.map((n) => n.niveau) : [...NIVEAUX];
  });
  protected readonly filtresActifs = computed(
    () => !!this.q() || this.periodeDemandee() !== 'tout' || !!this.langue() || !!this.niveauDemande(),
  );

  /** Les bornes envoyées au serveur : celles de la période prédéfinie, ou les deux dates choisies. */
  private readonly bornes = computed(() =>
    this.periodeDemandee() === 'personnalisee'
      ? { du: this.du() || undefined, au: this.au() || undefined }
      : bornesPeriode(this.periodeDemandee(), new Date()),
  );
  protected readonly dateIncoherente = computed(() => {
    const { du, au } = this.bornes();
    return !!du && !!au && du > au;
  });

  protected readonly saisie = signal('');
  private minuterie: ReturnType<typeof setTimeout> | undefined;
  protected readonly assistantOuvert = signal(false);

  protected readonly liste = resource({
    params: () => {
      const siteId = this.site.id();
      const version = this.fiche.version();
      if (!siteId || this.dateIncoherente()) {
        return undefined;
      }
      return {
        version,
        siteId,
        texte: this.q()?.trim() || undefined,
        ...this.bornes(),
        langueId: this.langue() || undefined,
        niveau: this.niveauDemande() ?? undefined,
        page: this.pageDemandee(),
        taille: this.tailleDemandee(),
      };
    },
    loader: ({ params: { version: _, ...filtres } }) => this.api.lister(filtres),
  });

  protected readonly erreur = computed(() => {
    const erreur = this.liste.error();
    return erreur ? lireProbleme(erreur).title : null;
  });
  protected readonly pages = computed(() => {
    const l = this.liste.hasValue() ? this.liste.value() : null;
    return l ? pagesAffichees(l.page, l.nombreDePages) : [];
  });
  protected readonly plage = computed(() => {
    const l = this.liste.hasValue() ? this.liste.value() : null;
    return l ? plageAffichee(l.page, l.taille, l.totalFiltre, 'Aucun encaissement') : '';
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
    inject(DestroyRef).onDestroy(() => clearTimeout(this.minuterie));
  }

  ngOnInit(): void {
    this.saisie.set(this.q() ?? '');
  }

  protected taper(evenement: Event): void {
    this.saisie.set((evenement.target as HTMLInputElement).value);
    clearTimeout(this.minuterie);
    this.minuterie = setTimeout(() => this.naviguer({ q: this.saisie().trim() || null }, true), DELAI_DE_FRAPPE);
  }

  protected choisirPeriode(evenement: Event): void {
    const cle = (evenement.target as HTMLSelectElement).value as ClePeriode;
    // Les deux dates ne servent qu'à « Entre deux dates » ; on part du mois en cours pour ne pas ouvrir sur une liste vide.
    const mois = bornesPeriode('mois', new Date());
    this.naviguer({
      periode: cle === 'tout' ? null : cle,
      du: cle === 'personnalisee' ? (this.du() ?? mois.du) : null,
      au: cle === 'personnalisee' ? (this.au() ?? mois.au) : null,
    });
  }

  protected choisirDate(cle: 'du' | 'au', evenement: Event): void {
    this.naviguer({ [cle]: (evenement.target as HTMLInputElement).value || null });
  }

  protected choisirLangue(evenement: Event): void {
    const langueId = (evenement.target as HTMLSelectElement).value || null;
    const langue = langueId ? this.referentiel.langue(langueId) : undefined;
    // Un niveau que la langue ne propose pas est retiré du filtre.
    const niveau = this.niveauDemande();
    const garde = niveau && (!langue || langue.niveaux.some((n) => n.niveau === niveau)) ? niveau : null;
    this.naviguer({ langue: langueId, niveau: garde });
  }

  protected choisirNiveau(evenement: Event): void {
    this.naviguer({ niveau: (evenement.target as HTMLSelectElement).value || null });
  }

  protected changerDeTaille(evenement: Event): void {
    this.naviguer({ taille: Number((evenement.target as HTMLSelectElement).value) });
  }

  protected allerA(page: number): void {
    void this.router.navigate([], { queryParams: { page: page > 1 ? page : null }, queryParamsHandling: 'merge' });
    document.querySelector('#liste-encaissements')?.scrollIntoView({ block: 'start', behavior: 'smooth' });
  }

  protected reinitialiser(): void {
    clearTimeout(this.minuterie);
    this.saisie.set('');
    void this.router.navigate([], { queryParams: { taille: this.taille() ?? null } });
  }

  protected voirApprenant(id: string): void {
    this.fiche.ouvrir('apprenant', id);
  }

  protected actualiser(): void {
    this.liste.reload();
  }

  /** Toute modification d'un filtre revient à la première page. */
  private naviguer(changements: Record<string, string | number | null | undefined>, remplacer = false): void {
    void this.router.navigate([], {
      queryParams: { ...changements, page: null },
      queryParamsHandling: 'merge',
      replaceUrl: remplacer,
    });
  }
}
