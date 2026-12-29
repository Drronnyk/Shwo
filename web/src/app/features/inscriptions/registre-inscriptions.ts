import {
  ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, effect, inject, input, resource, signal,
} from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import {
  ArrowUpRight, CalendarClock, ChevronLeft, ChevronRight, CircleAlert, CirclePause, CirclePlay, CircleStop, CircleX, ClipboardPlus,
  Eye, FolderOpen, GraduationCap, HandCoins, RefreshCw, RotateCcw, Search,
} from 'lucide';
import type { IconNode } from 'lucide';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { NIVEAUX } from '../../core/langues';
import { IndicateursInscriptions, LigneInscription, Niveau, VueInscriptions } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { aujourdhuiIso } from '../../shared/format/dates';
import { formaterFcfa } from '../../shared/format/fcfa';
import { libelleStatut, tonStatut } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { BoutonFiltres } from '../../shared/ui/bouton-filtres';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { Montant } from '../../shared/ui/montant';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { pagesAffichees, plageAffichee } from '../apprenants/pagination';
import { AssistantEncaissement } from '../encaissements/assistant-encaissement';
import { AssistantInscription } from './assistant-inscription';
import { FormulaireInscription, PassageAuNiveauSuivant } from './formulaire-inscription';

const TAILLES = [15, 25, 50] as const;
const DELAI_DE_FRAPPE = 300;

interface Indicateur {
  cle: keyof IndicateursInscriptions;
  vue: VueInscriptions;
  libelle: string;
  detail: string;
  icone: IconNode;
  ton: 'neutre' | 'vert' | 'rouge';
}

const INDICATEURS: Indicateur[] = [
  { cle: 'enCours', vue: 'EnCours', libelle: 'En cours', detail: 'Cours suivis aujourd’hui', icone: GraduationCap, ton: 'neutre' },
  { cle: 'finissentBientot', vue: 'FinissentBientot', libelle: 'Finissent bientôt', detail: 'Niveau fini dans les 14 jours', icone: CalendarClock, ton: 'neutre' },
  { cle: 'pretesPourNiveauSuivant', vue: 'PretesPourNiveauSuivant', libelle: 'Prêts pour la suite', detail: 'Niveau fini et soldé', icone: ArrowUpRight, ton: 'vert' },
  { cle: 'enRetard', vue: 'EnRetard', libelle: 'En retard', detail: 'Frais ou solde du niveau', icone: CircleAlert, ton: 'rouge' },
];

const VUES: { cle: VueInscriptions; libelle: string }[] = [
  { cle: 'EnCours', libelle: 'En cours' },
  { cle: 'FinissentBientot', libelle: 'Finissent bientôt' },
  { cle: 'NiveauFini', libelle: 'Niveau fini' },
  { cle: 'PretesPourNiveauSuivant', libelle: 'Prêts pour la suite' },
  { cle: 'EnRetard', libelle: 'En retard' },
  { cle: 'Suspendues', libelle: 'Suspendues' },
  { cle: 'Terminees', libelle: 'Terminées' },
  { cle: 'Annulees', libelle: 'Annulées' },
];

/**
 * L'onglet Inscriptions : le registre des cours du site. Qui suit quel cours, où il en est, où en est l'argent,
 * et ce qu'il faut faire : encaisser, débuter le niveau suivant, suspendre, reprendre, terminer, annuler.
 * Tout l'état vit dans l'adresse, comme pour les apprenants et les encaissements.
 */
@Component({
  selector: 'shwo-registre-inscriptions',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    Chargement, DatePipe, RouterLink, TelephonePipe, Bouton, BoutonFiltres, Icone, MenuLigne, Montant, PanneauFiche, Pastille,
    AssistantEncaissement, AssistantInscription, FormulaireInscription, Visage,
  ],
  templateUrl: './registre-inscriptions.html',
  styleUrl: './registre-inscriptions.scss',
})
export class RegistreInscriptions implements OnInit {
  readonly q = input<string>();
  readonly vue = input<string>();
  readonly langue = input<string>();
  readonly niveau = input<string>();
  readonly page = input<string>();
  readonly taille = input<string>();
  /** Présent dans l'adresse (?nouvelle=1) quand l'accueil envoie inscrire : l'assistant s'ouvre tout de suite. */
  readonly nouvelle = input<string>();

  private readonly api = inject(InscriptionsApi);
  private readonly router = inject(Router);
  private readonly fiche = inject(FicheOuverte);
  private readonly site = inject(SiteCourant);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = {
    recherche: Search, nouvelle: ClipboardPlus, actualiser: RefreshCw, reinitialiser: RotateCcw, precedent: ChevronLeft,
    suivant: ChevronRight, alerte: CircleAlert, voir: Eye, dossier: FolderOpen, encaisser: HandCoins, niveau: ArrowUpRight,
    suspendre: CirclePause, reprendre: CirclePlay, terminer: CircleStop, annuler: CircleX,
  };
  protected readonly indicateurs = INDICATEURS;
  protected readonly vues = VUES;
  protected readonly tailles = TAILLES;
  protected readonly libelleStatut = libelleStatut;
  protected readonly tonStatut = tonStatut;

  protected readonly siteId = computed(() => this.site.id());
  protected readonly nomDuSite = computed(() => {
    const id = this.site.id();
    return id ? this.referentiel.nomSite(id) : '';
  });

  protected readonly pageDemandee = computed(() => Math.max(1, Number.parseInt(this.page() ?? '1', 10) || 1));
  protected readonly tailleDemandee = computed(() => {
    const t = Number.parseInt(this.taille() ?? '', 10);
    return (TAILLES as readonly number[]).includes(t) ? t : TAILLES[0];
  });
  protected readonly vueDemandee = computed<VueInscriptions | null>(() =>
    VUES.some((v) => v.cle === this.vue()) ? (this.vue() as VueInscriptions) : null,
  );
  protected readonly niveauDemande = computed<Niveau | null>(() =>
    (NIVEAUX as readonly string[]).includes(this.niveau() ?? '') ? (this.niveau() as Niveau) : null,
  );
  protected readonly niveauxProposes = computed(() => {
    const langue = this.langue() ? this.referentiel.langue(this.langue()!) : undefined;
    return langue ? langue.niveaux.map((n) => n.niveau) : [...NIVEAUX];
  });
  protected readonly filtresActifs = computed(
    () => !!this.q() || !!this.vueDemandee() || !!this.langue() || !!this.niveauDemande(),
  );

  protected readonly saisie = signal('');
  private minuterie: ReturnType<typeof setTimeout> | undefined;

  protected readonly liste = resource({
    params: () => {
      const siteId = this.site.id();
      const version = this.fiche.version();
      return siteId
        ? {
            version,
            siteId,
            texte: this.q()?.trim() || undefined,
            vue: this.vueDemandee() ?? undefined,
            langueId: this.langue() || undefined,
            niveau: this.niveauDemande() ?? undefined,
            page: this.pageDemandee(),
            taille: this.tailleDemandee(),
          }
        : undefined;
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
    return l ? plageAffichee(l.page, l.taille, l.totalFiltre, 'Aucune inscription') : '';
  });

  // ─── Les volets ──────────────────────────────────────────────────────
  protected readonly nouvelleOuverte = signal(false);
  protected readonly aEncaisser = signal<LigneInscription | null>(null);
  protected readonly suivant = signal<{ ligne: LigneInscription; passage: PassageAuNiveauSuivant } | null>(null);


  constructor() {
    void this.referentiel.charger().catch(() => undefined);
    effect(() => {
      if (this.nouvelle()) {
        this.nouvelleOuverte.set(true);
        // L'adresse redevient /inscriptions : actualiser la page ne rouvre pas l'assistant.
        void this.router.navigate([], { queryParams: { nouvelle: null }, queryParamsHandling: 'merge', replaceUrl: true });
      }
    });
    inject(DestroyRef).onDestroy(() => clearTimeout(this.minuterie));
  }

  ngOnInit(): void {
    this.saisie.set(this.q() ?? '');
  }

  /** « semaine 6 sur 12 », et la part du niveau écoulée pour la barre. */
  protected avancement(l: LigneInscription): { texte: string; part: number } {
    const jour = (iso: string) => Date.UTC(+iso.slice(0, 4), +iso.slice(5, 7) - 1, +iso.slice(8, 10)) / 86_400_000;
    const total = Math.max(1, Math.round((jour(l.dateFinNiveau) - jour(l.dateDebut)) / 7));
    const aujourdHui = jour(aujourdhuiIso());
    if (l.statut === 'Annulee') {
      return { texte: 'Annulé', part: 0 };
    }
    if (l.statut === 'Terminee') {
      return { texte: 'Terminé', part: 100 };
    }
    if (aujourdHui < jour(l.dateDebut)) {
      return { texte: `Commence dans ${Math.ceil(jour(l.dateDebut) - aujourdHui)} j`, part: 0 };
    }
    if (aujourdHui >= jour(l.dateFinNiveau)) {
      return { texte: `Niveau fini (${total} semaines)`, part: 100 };
    }
    const semaine = Math.min(total, Math.floor((aujourdHui - jour(l.dateDebut)) / 7) + 1);
    return { texte: `Semaine ${semaine} sur ${total}`, part: Math.round(((aujourdHui - jour(l.dateDebut)) / (total * 7)) * 100) };
  }

  protected partPayee(l: LigneInscription): number {
    return l.totalDu > 0 ? Math.min(100, Math.round((l.totalPaye / l.totalDu) * 100)) : 100;
  }

  // ─── Filtres et pages ───────────────────────────────────────────────────────────────────
  protected taper(evenement: Event): void {
    this.saisie.set((evenement.target as HTMLInputElement).value);
    clearTimeout(this.minuterie);
    this.minuterie = setTimeout(() => this.naviguer({ q: this.saisie().trim() || null }, true), DELAI_DE_FRAPPE);
  }

  protected filtrerParVue(vue: VueInscriptions | null): void {
    this.naviguer({ vue: this.vueDemandee() === vue ? null : vue });
  }

  protected choisirVue(evenement: Event): void {
    this.naviguer({ vue: (evenement.target as HTMLSelectElement).value || null });
  }

  protected choisirLangue(evenement: Event): void {
    const langueId = (evenement.target as HTMLSelectElement).value || null;
    const langue = langueId ? this.referentiel.langue(langueId) : undefined;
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
    document.querySelector('#registre-inscriptions')?.scrollIntoView({ block: 'start', behavior: 'smooth' });
  }

  protected reinitialiser(): void {
    clearTimeout(this.minuterie);
    this.saisie.set('');
    void this.router.navigate([], { queryParams: { taille: this.taille() ?? null } });
  }

  protected actualiser(): void {
    this.liste.reload();
  }

  protected voirApprenant(id: string): void {
    this.fiche.ouvrir('apprenant', id);
  }

  // ─── Actions d'une ligne ────────────────────────────────────────────────────────────────
  protected encaisser(l: LigneInscription): void {
    this.aEncaisser.set(l);
  }

  protected debuterNiveauSuivant(l: LigneInscription): void {
    if (l.niveauSuivant) {
      const avance = Math.max(0, l.totalPaye - l.totalDu);
      this.suivant.set({ ligne: l, passage: { inscriptionId: l.inscriptionId, langueId: l.langueId, niveau: l.niveauSuivant, avance } });
    }
  }

  protected async niveauSuivantDebute(id: string): Promise<void> {
    const s = this.suivant();
    this.suivant.set(null);
    this.notifications.afficher(`${s?.ligne.prenom} ${s?.ligne.nom} commence le ${s?.passage.niveau}. Le niveau précédent est terminé.`);
    this.liste.reload();
    await this.router.navigate(['/inscriptions', id]);
  }

  protected async suspendre(l: LigneInscription): Promise<void> {
    await this.confirmation.demander({
      operation: `suspendre le cours de ${l.prenom} ${l.nom}`,
      consequence: l.resteAPayer > 0 ? `Les ${formaterFcfa(l.resteAPayer)} FCFA encore dus restent à payer.` : undefined,
      bouton: 'Suspendre',
      danger: true,
      faire: () => this.appliquer(this.api.suspendre(l.inscriptionId), `Cours de ${l.prenom} ${l.nom} suspendu. Le solde dû reste inchangé.`),
    });
  }

  protected async reprendre(l: LigneInscription): Promise<void> {
    await this.confirmation.demander({
      operation: `reprendre le cours de ${l.prenom} ${l.nom}`,
      bouton: 'Reprendre',
      faire: () => this.appliquer(this.api.reprendre(l.inscriptionId), `${l.prenom} ${l.nom} reprend son cours.`),
    });
  }

  protected async terminer(l: LigneInscription): Promise<void> {
    const reste = l.resteAPayer > 0 ? ` Les ${formaterFcfa(l.resteAPayer)} FCFA encore dus restent à payer.` : '';
    await this.confirmation.demander({
      operation: `terminer le cours de ${l.prenom} ${l.nom}`,
      consequence:
        `${this.referentiel.nomFormation(l)} s’arrête définitivement : il ne pourra plus reprendre.${reste} `
        + 'Pour une pause, choisissez plutôt « Suspendre ».',
      bouton: 'Terminer',
      danger: true,
      saisie: { libelle: 'Date de fin', type: 'date', valeur: aujourdhuiIso(), min: l.dateDebut },
      faire: (dateFin) =>
        this.appliquer(
          this.api.terminer(l.inscriptionId, dateFin || null),
          `Cours de ${l.prenom} ${l.nom} terminé.${l.resteAPayer > 0 ? ' Le solde restant est toujours dû.' : ''}`,
        ),
    });
  }

  /** Un cours terminé et soldé a bien eu lieu : il n'y a rien à annuler. */
  protected peutAnnuler(l: LigneInscription): boolean {
    return l.statut === 'Terminee' ? l.resteAPayer > 0 : l.statut !== 'Annulee';
  }

  /** Pour une inscription faite par erreur. L'argent déjà reçu s'annule d'abord, paiement par paiement. */
  protected async annuler(l: LigneInscription): Promise<void> {
    if (l.totalPaye > (l.avanceRecue ?? 0)) {
      this.notifications.afficher(`Annulez d’abord les paiements de ${l.prenom} ${l.nom}, dans son dossier.`, 'erreur');
      return;
    }
    const reste = l.resteAPayer > 0 ? ` Les ${formaterFcfa(l.resteAPayer)} FCFA encore dus ne le seront plus.` : '';
    await this.confirmation.demander({
      operation: `annuler l’inscription de ${l.prenom} ${l.nom}`,
      consequence:
        `${this.referentiel.nomFormation(l)}.${reste} C’est définitif.`
        + (l.statut === 'Terminee' ? '' : ' Si les cours s’arrêtent, choisissez plutôt « Terminer ».'),
      bouton: 'Annuler l’inscription',
      danger: true,
      saisie: {
        libelle: 'Motif',
        type: 'text',
        exemple: 'Ex. mauvais niveau, inscrit deux fois',
        obligatoire: 'Indiquez le motif : il reste dans le dossier.',
      },
      faire: (motif) => this.appliquer(this.api.annuler(l.inscriptionId, motif), `Inscription de ${l.prenom} ${l.nom} annulée.`),
    });
  }

  private async appliquer(action: Promise<unknown>, succes: string): Promise<void> {
    await action;
    this.notifications.afficher(succes);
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
