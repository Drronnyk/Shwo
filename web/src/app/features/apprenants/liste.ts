import {
  ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, resource, signal,
} from '@angular/core';
import { Router } from '@angular/router';
import {
  ArchiveRestore, ChevronLeft, ChevronRight, CircleAlert, Eye, GraduationCap, Pencil, Phone, RefreshCw, RotateCcw, Search, Trash2,
  UserRoundPlus, UserRoundX, UsersRound,
} from 'lucide';
import type { IconNode } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { ChampRecherche, LigneApprenant, SituationApprenant } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { BoutonFiltres } from '../../shared/ui/bouton-filtres';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { Pastille, TonPastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { pagesAffichees, plageAffichee } from './pagination';

const TAILLES = [15, 25, 50] as const;

const SITUATIONS: Record<SituationApprenant, { libelle: string; ton: TonPastille }> = {
  Inscrit: { libelle: 'Inscrit', ton: 'actif' },
  EnRetard: { libelle: 'En retard', ton: 'alerte' },
  SansInscription: { libelle: 'Sans inscription', ton: 'neutre' },
  Client: { libelle: 'Client', ton: 'neutre' },
  Archive: { libelle: 'Archivé', ton: 'neutre' },
};

const CHAMPS: { valeur: ChampRecherche; libelle: string }[] = [
  { valeur: 'Tout', libelle: 'Partout' },
  { valeur: 'Nom', libelle: 'Nom et prénom' },
  { valeur: 'Telephone', libelle: 'Téléphone' },
  { valeur: 'Email', libelle: 'E-mail' },
];

interface Indicateur {
  cle: 'total' | 'inscrits' | 'enRetard' | 'sansInscription';
  libelle: string;
  detail: string;
  icone: IconNode;
  /** Le filtre appliqué en cliquant sur la carte. Null : retire le filtre de situation. */
  situation: SituationApprenant | null;
  ton: 'neutre' | 'vert' | 'rouge';
}

const INDICATEURS: Indicateur[] = [
  { cle: 'total', libelle: 'Apprenants', detail: 'Clients non comptés', icone: UsersRound, situation: null, ton: 'neutre' },
  { cle: 'inscrits', libelle: 'Inscrits', detail: 'Au moins une formation en cours', icone: GraduationCap, situation: 'Inscrit', ton: 'vert' },
  { cle: 'enRetard', libelle: 'En retard', detail: 'Frais ou solde du niveau en retard', icone: CircleAlert, situation: 'EnRetard', ton: 'rouge' },
  { cle: 'sansInscription', libelle: 'Sans inscription', detail: 'Aucune formation en cours', icone: UserRoundX, situation: 'SansInscription', ton: 'neutre' },
];

const DELAI_DE_FRAPPE = 300;

/**
 * Les apprenants et les clients du site affiché, page par page : indicateurs en haut, recherche et filtres, tableau, pagination.
 * Tout l'état (recherche, filtres, page, taille) vit dans l'adresse : le bouton Retour du navigateur,
 * un favori ou un lien partagé retrouvent exactement la même liste.
 */
@Component({
  selector: 'shwo-liste-apprenants',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, BoutonFiltres, Chargement, Icone, MenuLigne, Pastille, TelephonePipe, Visage],
  templateUrl: './liste.html',
  styleUrl: './liste.scss',
})
export class ListeApprenants implements OnInit {
  // Lus dans l'adresse (?q=…&page=…).
  readonly q = input<string>();
  readonly champ = input<string>();
  readonly situation = input<string>();
  readonly langue = input<string>();
  readonly page = input<string>();
  readonly taille = input<string>();

  private readonly api = inject(ApprenantsApi);
  private readonly router = inject(Router);
  private readonly fiche = inject(FicheOuverte);
  private readonly session = inject(Session);
  private readonly site = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = {
    recherche: Search, nouveau: UserRoundPlus, actualiser: RefreshCw, reinitialiser: RotateCcw, telephone: Phone,
    precedent: ChevronLeft, suivant: ChevronRight, alerte: CircleAlert,
    voir: Eye, modifier: Pencil, archiver: Trash2, remettre: ArchiveRestore,
  };
  protected readonly tailles = TAILLES;
  protected readonly champs = CHAMPS;
  protected readonly indicateurs = INDICATEURS;
  protected readonly situations = SITUATIONS;

  /** Enregistrer et modifier : le secrétariat. Archiver : le directeur seul. Voir : tout le personnel. */
  protected readonly peutEnregistrer = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  protected readonly peutArchiver = computed(() => this.session.aLeRole('Directeur'));
  /** Les archivés ne se proposent qu'au directeur : lui seul peut les remettre dans la liste. */
  protected readonly listeDesSituations = computed(() =>
    (Object.keys(SITUATIONS) as SituationApprenant[])
      .filter((s) => s !== 'Archive' || this.peutArchiver())
      .map((s) => ({ valeur: s, libelle: s === 'Archive' ? 'Archivés' : SITUATIONS[s].libelle })),
  );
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
  protected readonly champDemande = computed<ChampRecherche>(() =>
    CHAMPS.some((c) => c.valeur === this.champ()) ? (this.champ() as ChampRecherche) : 'Tout',
  );
  protected readonly situationDemandee = computed<SituationApprenant | null>(() =>
    this.situation() && this.situation()! in SITUATIONS ? (this.situation() as SituationApprenant) : null,
  );
  protected readonly filtresActifs = computed(
    () => !!this.q() || this.champDemande() !== 'Tout' || !!this.situationDemandee() || !!this.langue(),
  );

  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);

  /** Ce que tape l'utilisateur, envoyé dans l'adresse 300 ms après la dernière touche. */
  protected readonly saisie = signal('');
  private minuterie: ReturnType<typeof setTimeout> | undefined;

  protected readonly liste = resource({
    params: () => {
      const siteId = this.site.id();
      // Lu ici pour recharger la liste quand une fiche ouverte par-dessus a été modifiée.
      const version = this.fiche.version();
      return siteId
        ? {
            version,
            siteId,
            q: this.q()?.trim() || undefined,
            champ: this.champDemande() === 'Tout' ? undefined : this.champDemande(),
            situation: this.situationDemandee() ?? undefined,
            langueId: this.langue() || undefined,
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
    return l ? plageAffichee(l.page, l.taille, l.totalFiltre) : '';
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

  protected choisir(cle: 'champ' | 'situation' | 'langue', evenement: Event): void {
    const valeur = (evenement.target as HTMLSelectElement).value;
    this.naviguer({ [cle]: valeur || null });
  }

  protected filtrerParSituation(situation: SituationApprenant | null): void {
    this.naviguer({ situation: this.situationDemandee() === situation ? null : situation });
  }

  protected changerDeTaille(evenement: Event): void {
    this.naviguer({ taille: Number((evenement.target as HTMLSelectElement).value) });
  }

  protected allerA(page: number): void {
    // Changer de page garde les filtres ; on remonte en haut du tableau.
    void this.router.navigate([], { queryParams: { page: page > 1 ? page : null }, queryParamsHandling: 'merge' });
    document.querySelector('#liste-apprenants')?.scrollIntoView({ block: 'start', behavior: 'smooth' });
  }

  protected reinitialiser(): void {
    clearTimeout(this.minuterie);
    this.saisie.set('');
    void this.router.navigate([], { queryParams: { taille: this.taille() ?? null } });
  }

  /** Ouvre la fiche en panneau par-dessus la liste ; « Modifier » l'ouvre directement en modification. */
  /** Le formulaire vide, en panneau : la liste et ses filtres restent derrière. */
  protected creer(): void {
    this.fiche.creer('apprenant');
  }

  protected voir(id: string, edition = false): void {
    this.fiche.ouvrir('apprenant', id, { edition });
  }

  protected actualiser(): void {
    this.liste.reload();
  }

  protected async archiver(apprenant: LigneApprenant): Promise<void> {
    await this.confirmation.demander({
      operation: `archiver ${apprenant.prenom} ${apprenant.nom}`,
      consequence:
        'La fiche n’apparaît plus dans la liste ni dans la recherche, et l’accès à l’espace apprenant est fermé. '
        + 'Les inscriptions, les paiements et les reçus restent conservés.',
      bouton: 'Archiver',
      danger: true,
      faire: async () => {
        await this.api.archiver(apprenant.id);
        this.notifications.afficher(`Fiche de ${apprenant.prenom} ${apprenant.nom} archivée.`);
        this.liste.reload();
      },
    });
  }

  protected async remettre(apprenant: LigneApprenant): Promise<void> {
    try {
      await this.api.remettre(apprenant.id);
      this.notifications.afficher(`${apprenant.prenom} ${apprenant.nom} est de nouveau dans la liste.`);
      this.liste.reload();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.notifications.afficher(probleme.detail ?? probleme.title, 'erreur');
    }
  }

  /** Tout changement de recherche ou de filtre ramène à la première page. */
  private naviguer(parametres: Record<string, string | number | null>, remplacer = false): void {
    void this.router.navigate([], {
      queryParams: { ...parametres, page: null },
      queryParamsHandling: 'merge',
      replaceUrl: remplacer,
    });
  }
}
