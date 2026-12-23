import { ChangeDetectionStrategy, Component, LOCALE_ID, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe, formatDate } from '@angular/common';
import { RouterLink } from '@angular/router';
import {
  ArrowLeft, CalendarClock, CircleAlert, CircleCheck, ClipboardList, Printer, Receipt, UserRound, Wallet,
} from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { Echeance, PaiementEnregistre } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { formaterFcfa } from '../../shared/format/fcfa';
import { libelleEcheance, libelleMode, libelleStatut, nomComplet, tonStatut } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { Onglet, Onglets } from '../../shared/ui/onglets';
import { Pastille } from '../../shared/ui/pastille';
import { FormulaireEncaissement } from './formulaire-encaissement';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';

/**
 * Le dossier d'une inscription, au guichet : ce qui est dû, ce qui est payé, et l'encaissement.
 * Chaque onglet résume son contenu dans sa ligne de détail, calculée à partir des vraies données.
 */
@Component({
  selector: 'shwo-dossier-inscription',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, DatePipe, FcfaPipe, FormulaireEncaissement, Icone, Montant, Onglet, Onglets, PanneauFiche, Pastille, RouterLink, TelephonePipe],
  templateUrl: './dossier.html',
  styleUrl: './dossier.scss',
})
export class DossierInscription {
  readonly id = input.required<string>();

  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly apprenantsApi = inject(ApprenantsApi);
  private readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  private readonly locale = inject(LOCALE_ID);

  protected readonly icones = {
    retour: ArrowLeft, alerte: CircleAlert, ok: CircleCheck, encaisser: Wallet, imprimer: Printer,
    situation: ClipboardList, echeances: CalendarClock, paiements: Receipt, apprenant: UserRound,
  };
  protected readonly libelleEcheance = libelleEcheance;
  protected readonly libelleMode = libelleMode;
  protected readonly libelleStatut = libelleStatut;
  protected readonly tonStatut = tonStatut;
  protected readonly nomComplet = nomComplet;

  protected readonly inscription = resource({
    params: () => this.id(),
    loader: ({ params }) => this.inscriptionsApi.obtenir(params),
  });
  protected readonly apprenant = resource({
    params: () => this.inscription.value()?.apprenantId,
    loader: ({ params }) => this.apprenantsApi.obtenir(params),
  });

  protected readonly ongletActif = signal(0);
  protected readonly erreurChargement = computed(() => {
    const erreur = this.inscription.error();
    return erreur ? lireProbleme(erreur) : null;
  });

  protected readonly peutEncaisser = computed(
    () => this.session.aLeRole('Directeur', 'Secretaire') && this.inscription.value()?.statut !== 'Terminee',
  );

  // ─── Lignes de détail des onglets ────────────────────────────────────────────────────────
  protected readonly retards = computed(() => this.inscription.value()?.echeances.filter((e) => e.enRetard) ?? []);
  protected readonly paiementsValides = computed(() => this.inscription.value()?.paiements.filter((p) => !p.estAnnule) ?? []);

  protected readonly detailSituation = computed(() => {
    const i = this.inscription.value();
    if (!i) return '';
    if (i.resteAPayer === 0) {
      return i.avance > 0 ? `À jour, avance de ${formaterFcfa(i.avance)} FCFA` : 'À jour';
    }
    return `Reste ${formaterFcfa(i.resteAPayer)} FCFA, à solder avant le ${this.date(i.dateFinNiveau, 'd MMMM')}`;
  });

  protected readonly detailEcheances = computed(() => {
    const retards = this.retards();
    if (retards.length === 0) return 'Aucun retard';
    const plusAncien = retards[0];
    return retards.length === 1
      ? `1 en retard depuis le ${this.date(plusAncien.dateEcheance, 'd MMMM')}`
      : `${retards.length} en retard, la première depuis le ${this.date(plusAncien.dateEcheance, 'd MMMM')}`;
  });

  protected readonly detailPaiements = computed(() => {
    const valides = this.paiementsValides();
    const dernier = valides.at(-1);
    return dernier
      ? `Dernier : ${formaterFcfa(dernier.montant)} FCFA en ${libelleMode(dernier.mode)}, le ${this.date(dernier.datePaiement, 'd MMMM')}`
      : 'Aucun paiement encore';
  });

  // ─── Encaissement ────────────────────────────────────────────────────────────────────────
  protected readonly encaissementOuvert = signal(false);
  protected readonly dernierPaiement = signal<PaiementEnregistre | null>(null);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected echeanceTon(e: Echeance): 'actif' | 'alerte' | 'attente' {
    return e.estSoldee ? 'actif' : e.enRetard ? 'alerte' : 'attente';
  }

  protected ouvrirEncaissement(): void {
    this.dernierPaiement.set(null);
    this.encaissementOuvert.set(true);
  }

  protected paiementEnregistre(resultat: PaiementEnregistre): void {
    this.dernierPaiement.set(resultat);
    this.encaissementOuvert.set(false);
    this.inscription.reload();
  }

  private date(iso: string, format: string): string {
    return formatDate(iso, format, this.locale);
  }
}
