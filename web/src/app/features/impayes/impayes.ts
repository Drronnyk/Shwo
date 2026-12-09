import { ChangeDetectionStrategy, Component, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { ChevronRight, CircleAlert, CircleCheck } from 'lucide';
import { ImpayesApi } from '../../core/api/impayes-api';
import { lireProbleme } from '../../core/api/problemes';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { libelleStatut, tonStatut } from '../../shared/format/libelles';
import { TelephonePipe } from '../../shared/format/pipes';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { Pastille } from '../../shared/ui/pastille';
import { CleTri, libelleRetard, tonRetard, trierImpayes } from './tri';

const TRIS: { cle: CleTri; libelle: string }[] = [
  { cle: 'retard', libelle: 'Plus ancien retard' },
  { cle: 'montant', libelle: 'Plus gros montant' },
  { cle: 'nom', libelle: 'Nom' },
];

/**
 * Qui relancer aujourd'hui : les dossiers dont une échéance reste impayée plus de 7 jours après sa date.
 * La secrétaire voit son site. Le directeur voit tous les sites, ou celui choisi en haut de l'écran,
 * ou celui donné dans l'adresse (?site=…),
 * pour qu'un lien vers « les impayés d'Akwa » puisse se partager ou se mettre en favori.
 */
@Component({
  selector: 'shwo-impayes',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [RouterLink, DatePipe, TelephonePipe, Icone, Montant, Pastille],
  templateUrl: './impayes.html',
  styleUrl: './impayes.scss',
})
export class ListeDesImpayes {
  /** Le site choisi par le directeur, lu dans l'adresse. Absent : tous les sites. */
  readonly site = input<string>();

  private readonly api = inject(ImpayesApi);
  private readonly router = inject(Router);
  private readonly session = inject(Session);
  private readonly siteCourant = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = { alerte: CircleAlert, ok: CircleCheck, ouvrir: ChevronRight };
  protected readonly tris = TRIS;
  protected readonly libelleRetard = libelleRetard;
  protected readonly tonRetard = tonRetard;
  protected readonly libelleStatut = libelleStatut;
  protected readonly tonStatut = tonStatut;

  /** Le directeur n'est rattaché à aucun site : lui seul choisit. */
  protected readonly choisitLeSite = computed(() => this.session.utilisateur()?.siteId === null);
  protected readonly siteDemande = computed(() =>
    this.choisitLeSite() ? (this.site() ?? this.siteCourant.id()) : (this.session.utilisateur()?.siteId ?? null),
  );
  protected readonly tousLesSites = computed(() => this.siteDemande() === null);

  protected readonly liste = resource({
    params: () => ({ siteId: this.siteDemande() }),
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
    return site === null ? 'tous les sites' : `le site ${this.referentiel.nomSite(site)}`;
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected choisirSite(evenement: Event): void {
    const site = (evenement.target as HTMLSelectElement).value;
    // Le choix fait ici devient aussi le site affiché en haut de l'écran.
    this.siteCourant.choisir(site || null);
    void this.router.navigate([], { queryParams: { site: site || null }, queryParamsHandling: 'merge' });
  }

  protected choisirTri(evenement: Event): void {
    this.tri.set((evenement.target as HTMLInputElement).value as CleTri);
  }
}
