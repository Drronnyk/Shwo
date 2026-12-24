import { ChangeDetectionStrategy, Component, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ChevronRight, CircleAlert, CircleCheck, RefreshCw } from 'lucide';
import { ImpayesApi } from '../../core/api/impayes-api';
import { Impaye } from '../../core/modeles';
import { lireProbleme } from '../../core/api/problemes';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { libelleStatut, tonStatut } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { Bouton } from '../../shared/ui/bouton';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { BoiteRelance } from './boite-relance';
import { accordDu, CleTri, libelleRetard, motifRetard, tonRetard, trierImpayes } from './tri';

const TRIS: { cle: CleTri; libelle: string }[] = [
  { cle: 'retard', libelle: 'Plus ancien retard' },
  { cle: 'montant', libelle: 'Plus gros montant' },
  { cle: 'nom', libelle: 'Nom' },
];

/**
 * Qui relancer aujourd'hui : des frais impayés 7 jours après le début, ou un solde dû après la fin du niveau.
 * La secrétaire voit son site. Le directeur voit le site choisi en haut de l'écran,
 * ou celui donné dans l'adresse (?site=…),
 * pour qu'un lien vers « les impayés d'Akwa » puisse se partager ou se mettre en favori.
 */
@Component({
  selector: 'shwo-impayes',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [BoiteRelance, Bouton, Chargement, RouterLink, DatePipe, TelephonePipe, Icone, Montant, Pastille, Visage],
  templateUrl: './impayes.html',
  styleUrl: './impayes.scss',
})
export class ListeDesImpayes {
  /** Le site choisi par le directeur, lu dans l'adresse. Absent : tous les sites. */
  readonly site = input<string>();

  private readonly api = inject(ImpayesApi);
  private readonly session = inject(Session);
  private readonly siteCourant = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = { alerte: CircleAlert, ok: CircleCheck, ouvrir: ChevronRight, actualiser: RefreshCw };
  protected readonly tris = TRIS;
  protected readonly libelleRetard = libelleRetard;
  protected readonly motifRetard = motifRetard;
  protected readonly accordDu = accordDu;
  protected readonly tonRetard = tonRetard;
  protected readonly libelleStatut = libelleStatut;
  protected readonly tonStatut = tonStatut;

  /** Le directeur n'est rattaché à aucun site : lui seul choisit. */
  protected readonly choisitLeSite = computed(() => this.session.utilisateur()?.siteId === null);
  protected readonly siteDemande = computed(() =>
    this.choisitLeSite() ? (this.site() ?? this.siteCourant.id()) : (this.session.utilisateur()?.siteId ?? null),
  );

  protected readonly liste = resource({
    // Pas d'appel tant que le site n'est pas connu (liste des sites en cours de chargement).
    params: () => {
      const siteId = this.siteDemande();
      return siteId ? { siteId } : undefined;
    },
    loader: ({ params }) => this.api.lister(params.siteId),
  });

  protected readonly tri = signal<CleTri>('retard');
  protected readonly dossiers = computed(() => trierImpayes(this.liste.value()?.dossiers ?? [], this.tri()));
  protected readonly plusAncienRetard = computed(() => Math.max(0, ...this.dossiers().map((d) => d.joursDeRetard)));

  protected readonly erreur = computed(() => {
    const erreur = this.liste.error();
    return erreur ? lireProbleme(erreur).title : null;
  });

  protected readonly perimetre = computed(() => {
    const site = this.siteDemande();
    return site === null ? 'votre site' : `le site ${this.referentiel.nomSite(site)}`;
  });

  /** Le dossier dont la relance est ouverte. */
  protected readonly aRelancer = signal<Impaye | null>(null);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected relanceEnvoyee(): void {
    this.aRelancer.set(null);
    this.liste.reload();
  }

  protected choisirTri(evenement: Event): void {
    this.tri.set((evenement.target as HTMLInputElement).value as CleTri);
  }
}
