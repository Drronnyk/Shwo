import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, resource } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { ArrowLeft, ChevronLeft, ChevronRight, CircleAlert, Printer } from 'lucide';
import { EncaissementsApi } from '../../core/api/encaissements-api';
import { lireProbleme } from '../../core/api/problemes';
import { LigneCaisse, PointDeCaisse, TotauxCaisse } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { SiteCourant } from '../../core/site-courant';
import { aujourdhuiIso, joursApres } from '../../shared/format/dates';
import { libelleMode } from '../../shared/format/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';

/**
 * Le point de caisse d'un jour, à comparer avec le tiroir et les comptes Mobile Money avant de fermer : le total par mode,
 * ce que chaque personne a encaissé, et chaque reçu. Il s'imprime en A4, avec une ligne pour signer.
 */
@Component({
  selector: 'shwo-point-de-caisse',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Chargement, DatePipe, Icone, Montant, RouterLink],
  templateUrl: './point-de-caisse.html',
  styleUrl: './point-de-caisse.scss',
})
export class PageCaisse {
  /** Lu dans l'adresse (?date=2027-05-20). Sans date : aujourd'hui. */
  readonly date = input<string>();

  private readonly api = inject(EncaissementsApi);
  private readonly router = inject(Router);
  private readonly site = inject(SiteCourant);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { retour: ArrowLeft, avant: ChevronLeft, apres: ChevronRight, imprimer: Printer, alerte: CircleAlert };
  protected readonly libelleMode = libelleMode;
  protected readonly modes: { cle: keyof TotauxCaisse; libelle: string }[] = [
    { cle: 'especes', libelle: libelleMode('Especes') },
    { cle: 'orangeMoney', libelle: libelleMode('OrangeMoney') },
    { cle: 'mtnMobileMoney', libelle: libelleMode('MtnMobileMoney') },
    { cle: 'virementBancaire', libelle: 'Virement' },
  ];

  protected readonly aujourdhui = aujourdhuiIso();
  protected readonly jour = computed(() => (/^\d{4}-\d{2}-\d{2}$/.test(this.date() ?? '') ? this.date()! : this.aujourdhui));
  protected readonly nomDuSite = computed(() => (this.site.id() ? this.referentiel.nomSite(this.site.id()!) : ''));

  protected readonly point = resource({
    params: () => (this.site.id() ? { siteId: this.site.id()!, date: this.jour() } : undefined),
    loader: ({ params }) => this.api.pointDeCaisse(params.siteId, params.date),
  });
  /** Pendant qu'on change de jour, les chiffres d'avant restent, estompés. */
  protected readonly donnees = linkedSignal<PointDeCaisse | undefined, PointDeCaisse | undefined>({
    source: () => (this.point.hasValue() ? this.point.value() : undefined),
    computation: (valeur, precedent) => valeur ?? precedent?.value,
  });
  protected readonly erreur = computed(() => {
    const erreur = this.point.error();
    return erreur ? lireProbleme(erreur).title : null;
  });

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected objet(l: LigneCaisse): string {
    if (l.document) return l.quantite && l.quantite > 1 ? `${l.quantite} × ${l.document}` : l.document;
    return l.langueId && l.niveau ? this.referentiel.nomFormation({ langueId: l.langueId, niveau: l.niveau, examen: l.examen }) : '';
  }

  protected decaler(jours: number): void {
    this.allerAu(joursApres(this.jour(), jours));
  }

  protected choisir(evenement: Event): void {
    this.allerAu((evenement.target as HTMLInputElement).value);
  }

  private allerAu(date: string): void {
    void this.router.navigate([], { queryParams: { date: date && date < this.aujourdhui ? date : null } });
  }

  protected imprimer(): void {
    window.print();
  }
}
