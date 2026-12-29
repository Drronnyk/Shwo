import {
  ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, input, resource, signal, viewChild,
} from '@angular/core';
import { Router } from '@angular/router';
import {
  BriefcaseBusiness, ChevronLeft, ChevronRight, CircleAlert, Eye, GraduationCap, Pencil, Phone, Power, PowerOff, RefreshCw,
  RotateCcw, Search, UserCog, UserRoundPlus, UsersRound,
} from 'lucide';
import type { IconNode } from 'lucide';
import { PersonnelApi } from '../../core/api/personnel-api';
import { lireProbleme } from '../../core/api/problemes';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { MembrePersonnel, Role, StatutMembre } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { libelleRole } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { BoutonFiltres } from '../../shared/ui/bouton-filtres';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { pagesAffichees, plageAffichee } from '../apprenants/pagination';
import { BoitePoste } from './boite-poste';
import { ROLES } from './formulaire-membre';

const TAILLES = [15, 25, 50] as const;

const STATUTS: { valeur: StatutMembre; libelle: string }[] = [
  { valeur: 'Actif', libelle: 'Actifs' },
  { valeur: 'Desactive', libelle: 'Désactivés' },
];

interface Indicateur {
  cle: 'total' | 'secretaires' | 'enseignants' | 'desactives';
  libelle: string;
  detail: string;
  icone: IconNode;
  /** Le filtre appliqué en cliquant sur la carte. Les deux null : retire les filtres de poste et de statut. */
  role: Role | null;
  statut: StatutMembre | null;
  ton: 'neutre' | 'vert' | 'rouge';
}

const INDICATEURS: Indicateur[] = [
  { cle: 'total', libelle: 'Personnel', detail: 'Sur ce site, directeurs compris', icone: UsersRound, role: null, statut: null, ton: 'neutre' },
  { cle: 'secretaires', libelle: 'Secrétaires', detail: 'Accueil et encaissements', icone: BriefcaseBusiness, role: 'Secretaire', statut: null, ton: 'neutre' },
  { cle: 'enseignants', libelle: 'Enseignants', detail: 'Donnent des cours sur ce site', icone: GraduationCap, role: 'Enseignant', statut: null, ton: 'vert' },
  { cle: 'desactives', libelle: 'Désactivés', detail: 'Ont quitté le centre', icone: PowerOff, role: null, statut: 'Desactive', ton: 'rouge' },
];

const DELAI_DE_FRAPPE = 300;

/**
 * Le personnel du site affiché (et les directeurs, présents sur tous les sites), sur le modèle de la liste
 * des apprenants : indicateurs, recherche et filtres, tableau, menu « ⋮ », pagination. L'état vit dans l'adresse.
 */
@Component({
  selector: 'shwo-liste-personnel',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [BoitePoste, Bouton, BoutonFiltres, Chargement, Icone, MenuLigne, Pastille, TelephonePipe, Visage],
  templateUrl: './liste-personnel.html',
  styleUrl: './liste-personnel.scss',
})
export class ListePersonnel implements OnInit {
  // Lus dans l'adresse (?q=…&role=…).
  readonly q = input<string>();
  readonly role = input<string>();
  readonly statut = input<string>();
  readonly page = input<string>();
  readonly taille = input<string>();

  private readonly api = inject(PersonnelApi);
  private readonly router = inject(Router);
  private readonly fiche = inject(FicheOuverte);
  private readonly site = inject(SiteCourant);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = {
    recherche: Search, nouveau: UserRoundPlus, actualiser: RefreshCw, reinitialiser: RotateCcw, telephone: Phone,
    precedent: ChevronLeft, suivant: ChevronRight, alerte: CircleAlert,
    voir: Eye, modifier: Pencil, poste: UserCog, desactiver: PowerOff, reactiver: Power,
  };
  protected readonly tailles = TAILLES;
  protected readonly roles = ROLES;
  protected readonly statuts = STATUTS;
  protected readonly indicateurs = INDICATEURS;
  protected readonly libelleRole = libelleRole;

  protected readonly nomDuSite = computed(() => {
    const id = this.site.id();
    return id ? this.referentiel.nomSite(id) : '';
  });

  protected readonly pageDemandee = computed(() => Math.max(1, Number.parseInt(this.page() ?? '1', 10) || 1));
  protected readonly tailleDemandee = computed(() => {
    const t = Number.parseInt(this.taille() ?? '', 10);
    return (TAILLES as readonly number[]).includes(t) ? t : TAILLES[0];
  });
  protected readonly roleDemande = computed<Role | null>(() =>
    ROLES.includes(this.role() as Role) ? (this.role() as Role) : null,
  );
  protected readonly statutDemande = computed<StatutMembre | null>(() =>
    STATUTS.some((s) => s.valeur === this.statut()) ? (this.statut() as StatutMembre) : null,
  );
  protected readonly filtresActifs = computed(() => !!this.q() || !!this.roleDemande() || !!this.statutDemande());

  private readonly boitePoste = viewChild.required(BoitePoste);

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
            role: this.roleDemande() ?? undefined,
            statut: this.statutDemande() ?? undefined,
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

  protected estActif(i: Indicateur): boolean {
    return (i.role !== null && this.roleDemande() === i.role) || (i.statut !== null && this.statutDemande() === i.statut);
  }

  protected taper(evenement: Event): void {
    this.saisie.set((evenement.target as HTMLInputElement).value);
    clearTimeout(this.minuterie);
    this.minuterie = setTimeout(() => this.naviguer({ q: this.saisie().trim() || null }, true), DELAI_DE_FRAPPE);
  }

  protected choisir(cle: 'role' | 'statut', evenement: Event): void {
    this.naviguer({ [cle]: (evenement.target as HTMLSelectElement).value || null });
  }

  /** Un clic sur une carte filtre ; un second clic sur la même carte retire le filtre. */
  protected filtrerPar(i: Indicateur): void {
    if (i.role === null && i.statut === null) {
      this.naviguer({ role: null, statut: null });
    } else if (i.role !== null) {
      this.naviguer({ role: this.roleDemande() === i.role ? null : i.role });
    } else {
      this.naviguer({ statut: this.statutDemande() === i.statut ? null : i.statut });
    }
  }

  protected changerDeTaille(evenement: Event): void {
    this.naviguer({ taille: Number((evenement.target as HTMLSelectElement).value) });
  }

  protected allerA(page: number): void {
    void this.router.navigate([], { queryParams: { page: page > 1 ? page : null }, queryParamsHandling: 'merge' });
    document.querySelector('#liste-personnel')?.scrollIntoView({ block: 'start', behavior: 'smooth' });
  }

  protected reinitialiser(): void {
    clearTimeout(this.minuterie);
    this.saisie.set('');
    void this.router.navigate([], { queryParams: { taille: this.taille() ?? null } });
  }

  /** Ouvre la fiche en panneau par-dessus la liste ; « Modifier » l'ouvre directement en modification. */
  /** Le formulaire vide, en panneau : la liste et ses filtres restent derrière. */
  protected creer(): void {
    this.fiche.creer('membre');
  }

  protected voir(id: string, edition = false): void {
    this.fiche.ouvrir('membre', id, { edition });
  }

  protected actualiser(): void {
    this.liste.reload();
  }

  protected languesDe(membre: MembrePersonnel): string {
    return membre.languesEnseignees.map((l) => this.referentiel.nomLangue(l)).join(', ');
  }

  protected changerDePoste(membre: MembrePersonnel): void {
    this.boitePoste().ouvrir(membre, this.site.id());
  }

  protected posteChange(membre: MembrePersonnel): void {
    const ou = membre.siteId ? `site ${this.referentiel.nomSite(membre.siteId)}` : 'tous les sites';
    this.notifications.afficher(
      `${membre.prenom} ${membre.nom} est maintenant ${libelleRole(membre.role).toLowerCase()}, ${ou}.`,
    );
    this.liste.reload();
  }

  protected async desactiver(membre: MembrePersonnel): Promise<void> {
    await this.confirmation.demander({
      operation: `désactiver ${membre.prenom} ${membre.nom}`,
      consequence: 'Cette personne ne pourra plus se connecter. Sa fiche reste consultable.',
      bouton: 'Désactiver',
      danger: true,
      faire: () => this.changerActivation(membre, false, `${membre.prenom} ${membre.nom} est désactivé. Sa fiche reste consultable.`),
    });
  }

  /** Réactiver rend un accès : c'est confirmé aussi. */
  protected async reactiver(membre: MembrePersonnel): Promise<void> {
    await this.confirmation.demander({
      operation: `réactiver ${membre.prenom} ${membre.nom}`,
      consequence: 'Si cette personne a un compte, elle pourra de nouveau se connecter.',
      bouton: 'Réactiver',
      faire: () => this.changerActivation(membre, true, `${membre.prenom} ${membre.nom} est de nouveau actif.`),
    });
  }

  private async changerActivation(membre: MembrePersonnel, actif: boolean, succes: string): Promise<void> {
    await this.api.changerActivation(membre.id, actif);
    this.notifications.afficher(succes);
    this.liste.reload();
  }

  private naviguer(parametres: Record<string, string | number | null>, remplacer = false): void {
    void this.router.navigate([], {
      queryParams: { ...parametres, page: null },
      queryParamsHandling: 'merge',
      replaceUrl: remplacer,
    });
  }
}
