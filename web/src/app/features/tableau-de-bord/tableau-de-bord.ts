import { ChangeDetectionStrategy, Component, computed, inject, linkedSignal, resource, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CircleAlert, ClipboardList, HandCoins, UsersRound, Wallet } from 'lucide';
import { lireProbleme } from '../../core/api/problemes';
import { TableauDeBordApi } from '../../core/api/tableau-de-bord-api';
import { PeriodeTableau, TableauDeBord as Donnees } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { formaterFcfa } from '../../shared/format/fcfa';
import { Anneau, PartAnneau } from '../../shared/graphiques/anneau';
import { part } from '../../shared/graphiques/echelles';
import { GraphiqueMensuel, PointMensuel } from '../../shared/graphiques/graphique-mensuel';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { ComparaisonSites } from './comparaison-sites';
import { couleursDesLangues } from './couleurs';
import { FiltrePeriode } from './filtre-periode';
import { decaler, libelleMoisCourt, libelleMoisLong, libellePeriode, variation } from './periode';
import { StatutsInscriptions } from './statuts-inscriptions';

/** Au-delà, les langues les moins suivies se regroupent : un anneau reste lisible jusqu'à six parts. */
const LANGUES_AFFICHEES = 5;

const fcfa = (valeur: number): string => `${formaterFcfa(valeur)} FCFA`;
const nombre = (valeur: number): string => formaterFcfa(valeur);

/**
 * Le tableau de bord du site affiché en haut de l'écran, sur un mois, un trimestre ou une année.
 * Trois temps, toujours dans le même ordre : les chiffres-clés, l'argent, les apprenants
 * (puis, pour le directeur, la comparaison des sites). Changer de site ou de période met tout à jour d'un coup.
 */
@Component({
  selector: 'shwo-tableau-de-bord',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, RouterLink, Icone, Montant, Anneau, GraphiqueMensuel, FiltrePeriode, StatutsInscriptions, ComparaisonSites],
  templateUrl: './tableau-de-bord.html',
  styleUrl: './tableau-de-bord.scss',
})
export class TableauDeBord {
  private readonly api = inject(TableauDeBordApi);
  private readonly siteCourant = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);

  protected readonly icones = {
    alerte: CircleAlert, recettes: Wallet, impayes: HandCoins, apprenants: UsersRound, inscriptions: ClipboardList,
  };
  protected readonly fcfa = fcfa;
  protected readonly nombre = nombre;

  protected readonly periode = signal<PeriodeTableau>('Mois');
  /** Un jour de la période regardée ; null : celle d'aujourd'hui. */
  protected readonly date = signal<string | null>(null);

  protected readonly tableau = resource({
    params: () => {
      const siteId = this.siteCourant.id();
      return siteId ? { siteId, periode: this.periode(), date: this.date() } : undefined;
    },
    loader: ({ params }) => this.api.obtenir(params.siteId, params.periode, params.date),
  });

  /** Pendant un rechargement, l'écran garde les chiffres précédents, estompés : pas de saut de mise en page. */
  protected readonly donnees = linkedSignal<Donnees | undefined, Donnees | undefined>({
    source: () => this.tableau.value(),
    computation: (valeur, precedent) => valeur ?? precedent?.value,
  });
  protected readonly recharge = computed(() => this.tableau.isLoading() && this.donnees() !== undefined);

  protected readonly erreur = computed(() => {
    const erreur = this.tableau.error();
    return erreur ? lireProbleme(erreur).title : null;
  });

  protected readonly nomSite = computed(() => {
    const id = this.siteCourant.id();
    return id ? this.referentiel.nomSite(id) : '';
  });

  protected readonly libelle = computed(() => {
    const d = this.donnees();
    return d ? libellePeriode(d.periode, d.debut) : '';
  });

  protected readonly libellePrecedente = computed(() => {
    const d = this.donnees();
    return d ? libellePeriode(d.periode, decaler(d.periode, d.debut, -1)).toLowerCase() : '';
  });

  /** On ne va pas au-delà d'aujourd'hui : la période suivante n'a encore rien à montrer. */
  protected readonly estEnCours = computed(() => {
    const d = this.donnees();
    return !d || d.fin >= d.date;
  });

  protected readonly variationRecettes = computed(() => {
    const f = this.donnees()?.finances;
    return f ? variation(f.recettes, f.recettesPeriodePrecedente) : null;
  });

  protected readonly variationInscriptions = computed(() => {
    const e = this.donnees()?.effectifs;
    return e ? variation(e.nouvellesInscriptions, e.nouvellesPeriodePrecedente) : null;
  });

  private points(mesure: 'recettes' | 'nouvellesInscriptions'): PointMensuel[] {
    const d = this.donnees();
    if (!d) {
      return [];
    }
    return d.evolution.map((m) => {
      const premierDuMois = `${m.annee}-${String(m.mois).padStart(2, '0')}-01`;
      return {
        libelle: libelleMoisCourt(m.annee, m.mois),
        titre: libelleMoisLong(m.annee, m.mois),
        valeur: m[mesure],
        enPeriode: premierDuMois >= d.debut && premierDuMois <= d.fin,
      };
    });
  }

  protected readonly pointsRecettes = computed(() => this.points('recettes'));
  protected readonly pointsInscriptions = computed(() => this.points('nouvellesInscriptions'));

  protected readonly modes = computed<PartAnneau[]>(() => {
    const f = this.donnees()?.finances;
    if (!f) {
      return [];
    }
    return [
      { cle: 'especes', libelle: 'Espèces', valeur: f.especes, couleur: 'var(--serie-especes)' },
      { cle: 'orange', libelle: 'Orange Money', valeur: f.orangeMoney, couleur: 'var(--serie-orange)' },
      { cle: 'mtn', libelle: 'MTN Mobile Money', valeur: f.mtnMobileMoney, couleur: 'var(--serie-mtn)' },
      { cle: 'virement', libelle: 'Virement bancaire', valeur: f.virementBancaire, couleur: 'var(--serie-virement)' },
    ];
  });

  /** Chaque langue garde sa couleur, la même que partout dans Shwo ; les moins suivies se regroupent. */
  protected readonly langues = computed<PartAnneau[]>(() => {
    const liste = this.donnees()?.parLangue ?? [];
    const affichees = liste.slice(0, LANGUES_AFFICHEES);
    const couleurs = couleursDesLangues(affichees.map((l) => l.langueId), this.referentiel.langues());
    const parts = affichees.map((l) => ({
      cle: l.langueId,
      libelle: this.referentiel.langue(l.langueId)?.nom ?? 'Langue',
      valeur: l.actives,
      couleur: couleurs.get(l.langueId) ?? 'var(--serie-autres)',
    }));
    const reste = liste.slice(LANGUES_AFFICHEES).reduce((somme, l) => somme + l.actives, 0);
    return reste > 0 ? [...parts, { cle: 'autres', libelle: 'Autres langues', valeur: reste, couleur: 'var(--serie-autres)' }] : parts;
  });

  protected readonly impayes = computed(() => {
    const i = this.donnees()?.impayes;
    if (!i) {
      return null;
    }
    return { ...i, partFrais: part(i.frais, i.montant), partCours: part(i.cours, i.montant) };
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected naviguer(sens: -1 | 1): void {
    const d = this.donnees();
    if (d) {
      this.date.set(decaler(d.periode, d.debut, sens));
    }
  }

  protected revenirAujourdhui(): void {
    this.date.set(null);
  }
}
