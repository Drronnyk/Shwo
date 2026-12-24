import { ChangeDetectionStrategy, Component, computed, effect, inject, input, resource, signal } from '@angular/core';
import { Router } from '@angular/router';
import { CircleAlert, Eye, LayoutGrid, MapPin, Pencil, Phone, Plus, RefreshCw, Rows3 } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { SitesApi } from '../../core/api/sites-api';
import { preparation } from '../../core/langues';
import { ApercuSite } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { FicheSite } from './fiche-site';
import { FormulaireSite } from './formulaire-site';
import { resumeHoraires } from './horaires';
import { nomDuLieu } from './localisation';

type Vue = 'cartes' | 'tableau';

/**
 * L'onglet Sites (directeur) : les sites en cartes ou en tableau, avec son état, ses coordonnées, ses horaires, ses effectifs,
 * son personnel et les langues qu'il propose. Un clic ouvre la fiche dans le volet de droite ;
 * « Nouveau site » ouvre le formulaire de création. La vue choisie vit dans l'adresse, comme pour les langues.
 */
@Component({
  selector: 'shwo-liste-sites',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, TelephonePipe, Bouton, Icone, MenuLigne, PanneauFiche, Pastille, FicheSite, FormulaireSite],
  templateUrl: './liste-sites.html',
  styleUrl: './liste-sites.scss',
})
export class ListeSites {
  /** Lu dans l'adresse (?vue=tableau). */
  readonly vue = input<string>();
  /** ?nouveau=1 ouvre tout de suite le formulaire : c'est là que mène l'accueil d'un centre sans site. */
  readonly nouveau = input<string>();

  private readonly api = inject(SitesApi);
  private readonly router = inject(Router);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly nomDuLieu = nomDuLieu;
  protected readonly icones = {
    nouveau: Plus, actualiser: RefreshCw, alerte: CircleAlert, adresse: MapPin, telephone: Phone,
    cartes: LayoutGrid, tableau: Rows3, voir: Eye, modifier: Pencil,
  };
  protected readonly vueDemandee = computed<Vue>(() => (this.vue() === 'tableau' ? 'tableau' : 'cartes'));

  protected readonly apercu = resource({ loader: () => this.api.apercu() });
  protected readonly erreur = computed(() => {
    const erreur = this.apercu.error();
    return erreur ? lireProbleme(erreur).title : null;
  });

  /** Chaque site avec ses chiffres et ses langues : prêtes (proposées à l'inscription) et à compléter. */
  protected readonly cartes = computed(() => {
    const apercus = this.apercu.hasValue() ? this.apercu.value() : [];
    return this.referentiel.sites().map((site) => {
      const etats = this.referentiel.langues().map((langue) => ({ langue, p: preparation(langue, this.referentiel.tarifs(), site.id) }));
      return {
        site,
        apercu: apercus.find((a) => a.siteId === site.id),
        horaires: resumeHoraires(site.horaires),
        languesPretes: etats.filter((e) => e.p.prete).map((e) => e.langue),
        aCompleter: etats.filter((e) => e.p.ouverte && !e.p.prete).length,
      };
    });
  });
  protected readonly ouverts = computed(() => this.referentiel.sites().filter((s) => s.actif !== false).length);

  protected readonly ouvert = signal<string | null>(null);
  protected readonly siteOuvert = computed(() => this.cartes().find((c) => c.site.id === this.ouvert()) ?? null);
  /** La fiche s'ouvre directement en modification (menu ⋮ du tableau). */
  protected readonly edition = signal(false);
  protected readonly creation = signal(false);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
    effect(() => {
      if (this.nouveau()) {
        this.creation.set(true);
        // L'adresse redevient /sites : actualiser la page ne rouvre pas le formulaire.
        void this.router.navigate([], { queryParams: { nouveau: null }, queryParamsHandling: 'merge', replaceUrl: true });
      }
    });
  }

  protected changerDeVue(vue: Vue): void {
    void this.router.navigate([], { queryParams: { vue: vue === 'cartes' ? null : vue }, queryParamsHandling: 'merge' });
  }

  protected voir(id: string, edition = false): void {
    this.edition.set(edition);
    this.ouvert.set(id);
  }

  protected effectif(apercu: ApercuSite | undefined): number {
    return (apercu?.secretaires ?? 0) + (apercu?.enseignants ?? 0);
  }

  protected actualiser(): void {
    void this.referentiel.recharger();
    this.apercu.reload();
  }

  protected siteCree(): void {
    this.creation.set(false);
    this.notifications.afficher('Site créé. Ouvrez-y des langues et rattachez-y du personnel.');
    this.apercu.reload();
  }
}
