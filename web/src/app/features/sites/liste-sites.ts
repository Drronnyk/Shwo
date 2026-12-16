import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { Building2, CircleAlert, MapPin, Phone, Plus, RefreshCw } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { SitesApi } from '../../core/api/sites-api';
import { preparation } from '../../core/langues';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { FicheSite } from './fiche-site';
import { FormulaireSite } from './formulaire-site';
import { resumeHoraires } from './horaires';

/**
 * L'onglet Sites (directeur) : une carte par site, avec son état, ses coordonnées, ses horaires, ses effectifs,
 * son personnel et les langues qu'il propose. Un clic ouvre sa fiche dans le volet de droite ;
 * « Nouveau site » ouvre le formulaire de création.
 */
@Component({
  selector: 'shwo-liste-sites',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [TelephonePipe, Bouton, Icone, PanneauFiche, Pastille, FicheSite, FormulaireSite],
  templateUrl: './liste-sites.html',
  styleUrl: './liste-sites.scss',
})
export class ListeSites {
  private readonly api = inject(SitesApi);
  private readonly notifications = inject(Notifications);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { nouveau: Plus, actualiser: RefreshCw, alerte: CircleAlert, adresse: MapPin, telephone: Phone, site: Building2 };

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
  protected readonly creation = signal(false);
  protected readonly ongletCreation = signal('informations');
  protected readonly ongletsCreation: OngletFiche[] = [{ cle: 'informations', libelle: 'Informations', icone: Building2 }];

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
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
