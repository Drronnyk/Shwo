import { ChangeDetectionStrategy, Component, LOCALE_ID, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe, formatDate } from '@angular/common';
import { RouterLink } from '@angular/router';
import {
  ArrowLeft, ArrowLeftRight, BookOpen, CalendarClock, CircleAlert, CircleCheck, ClipboardList, Printer, Receipt, UserRound, Wallet,
} from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { SessionsApi } from '../../core/api/sessions-api';
import { Echeance, Inscription, Paiement, PaiementEnregistre, VenteDocument, VenteEnregistree } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { formaterFcfa } from '../../shared/format/fcfa';
import { libelleEcheance, libelleMode, libelleStatut, nomComplet, tonStatut } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { Onglet, Onglets } from '../../shared/ui/onglets';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { resumeEmploiDuTemps } from '../sessions/affichage';
import { ChangementCreneau } from './changement-creneau';
import { FormulaireEncaissement } from './formulaire-encaissement';
import { demandeAnnulationPaiement } from './annulation-paiement';
import { demandeAnnulationVente } from './annulation-vente';
import { FormulaireVente } from './formulaire-vente';
import { LivresCompris } from './livres-compris';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';

/**
 * Le dossier d'une inscription, au guichet : ce qui est dû, ce qui est payé, et l'encaissement.
 * Chaque onglet résume son contenu dans sa ligne de détail, calculée à partir des vraies données.
 */
@Component({
  selector: 'shwo-dossier-inscription',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    Bouton, ChangementCreneau, Chargement, DatePipe, FcfaPipe, FormulaireEncaissement, FormulaireVente, Icone, LivresCompris, Montant, Onglet, Onglets, PanneauFiche, Pastille,
    RouterLink, TelephonePipe, Visage,
  ],
  templateUrl: './dossier.html',
  styleUrl: './dossier.scss',
})
export class DossierInscription {
  readonly id = input.required<string>();

  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly apprenantsApi = inject(ApprenantsApi);
  private readonly sessionsApi = inject(SessionsApi);
  private readonly session = inject(Session);
  private readonly confirmation = inject(Confirmation);
  protected readonly referentiel = inject(Referentiel);
  private readonly locale = inject(LOCALE_ID);

  protected readonly icones = {
    retour: ArrowLeft, alerte: CircleAlert, ok: CircleCheck, encaisser: Wallet, imprimer: Printer,
    situation: ClipboardList, echeances: CalendarClock, paiements: Receipt, apprenant: UserRound, documents: BookOpen,
    creneau: ArrowLeftRight,
  };
  protected readonly emploiDuTemps = resumeEmploiDuTemps;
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

  /** En tête des panneaux (vente, encaissement, créneau) : on voit à qui on a affaire. */
  protected readonly photo = computed(() => {
    const a = this.apprenant.value();
    return a ? ({ sujet: 'apprenants', id: a.id, version: a.photoModifieeLe } as const) : null;
  });

  /** La session suivie, pour ses horaires et son enseignant. L'enseignant connecté n'a pas accès aux sessions. */
  protected readonly formation = resource({
    params: () => (this.session.aLeRole('Directeur', 'Secretaire') ? (this.inscription.value()?.sessionId ?? undefined) : undefined),
    loader: async ({ params }) => (await this.sessionsApi.obtenir(params)).session,
  });
  protected readonly changementOuvert = signal(false);

  protected readonly ongletActif = signal(0);
  protected readonly erreurChargement = computed(() => {
    const erreur = this.inscription.error();
    return erreur ? lireProbleme(erreur) : null;
  });

  /** La caisse du dossier : encaisser, vendre, annuler. L'enseignant consulte seulement. */
  protected readonly peutGerer = computed(() => this.session.aLeRole('Directeur', 'Secretaire'));
  /** Ni terminée ni annulée. */
  protected readonly ouverte = computed(() => ['Active', 'Suspendue'].includes(this.inscription.value()?.statut ?? ''));
  protected readonly peutVendre = computed(() => this.peutGerer() && this.ouverte());
  /** Les cours finis, ce qui reste dû se paie encore. */
  protected readonly peutEncaisser = computed(
    () => this.peutGerer() && (this.ouverte() || (this.inscription.value()?.resteAPayer ?? 0) > 0),
  );

  // ─── Lignes de détail des onglets ────────────────────────────────────────────────────────
  protected readonly retards = computed(() => this.inscription.value()?.echeances.filter((e) => e.enRetard) ?? []);
  protected readonly paiementsValides = computed(() => this.inscription.value()?.paiements.filter((p) => !p.estAnnule) ?? []);

  protected readonly ventesValides = computed(() => this.inscription.value()?.ventes.filter((v) => !v.estAnnulee) ?? []);

  /** Une inscription annulée ne donne plus droit à ses livres. */
  protected readonly livresCompris = computed(() => {
    const i = this.inscription.value();
    return i && i.statut !== 'Annulee' ? (i.livresCompris ?? []) : [];
  });
  protected readonly idsCompris = computed(() => this.livresCompris().map((l) => l.documentId));

  protected readonly detailDocuments = computed(() => {
    const valides = this.ventesValides();
    const livres = this.livresCompris();
    const aRemettre = livres.filter((l) => !l.remisLe).length;
    if (aRemettre > 0) return aRemettre === 1 ? '1 livre à remettre' : `${aRemettre} livres à remettre`;
    if (valides.length === 0 && livres.length > 0) return livres.length === 1 ? `${livres[0].titre}, remis` : `${livres.length} livres remis`;
    if (valides.length === 0) return 'Aucun document acheté';
    const exemplaires = valides.reduce((total, v) => total + v.quantite, 0);
    return exemplaires === 1 ? `${valides[0].titre}` : `${exemplaires} exemplaires achetés`;
  });

  protected readonly detailSituation = computed(() => {
    const i = this.inscription.value();
    if (!i) return '';
    if (i.statut === 'Annulee') return 'Annulée';
    if (i.resteAPayer === 0) {
      return i.avance > 0 ? `À jour, avance de ${formaterFcfa(i.avance)} FCFA` : 'À jour';
    }
    return `Reste ${formaterFcfa(i.resteAPayer)} FCFA, à solder avant le ${this.date(i.dateFinNiveau, 'd MMMM')}`;
  });

  protected readonly detailEcheances = computed(() => {
    const retards = this.retards();
    if (this.inscription.value()?.statut === 'Annulee') return 'Rien à payer';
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
      ? `Dernier : ${formaterFcfa(dernier.montant)} FCFA ${dernier.mode === 'VirementBancaire' ? 'par' : 'en'} ${libelleMode(dernier.mode)}, le ${this.date(dernier.datePaiement, 'd MMMM')}`
      : 'Aucun paiement encore';
  });

  // ─── Encaissement ────────────────────────────────────────────────────────────────────────
  protected readonly encaissementOuvert = signal(false);
  protected readonly dernierPaiement = signal<PaiementEnregistre | null>(null);

  /** Le paiement qu'on vient de faire : un document vendu dans la foulée rejoint sa facture. */
  protected readonly paiementDuCours = computed(
    () => this.paiementsValides().find((p) => p.id === this.dernierPaiement()?.paiementId) ?? null,
  );

  // ─── Vente de documents ──────────────────────────────────────────────────────────────────
  protected readonly venteOuverte = signal(false);
  protected readonly derniereVente = signal<VenteEnregistree | null>(null);

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected echeanceTon(e: Echeance): 'actif' | 'alerte' | 'attente' {
    return e.estSoldee ? 'actif' : e.enRetard ? 'alerte' : 'attente';
  }

  protected ouvrirEncaissement(): void {
    this.dernierPaiement.set(null);
    this.venteOuverte.set(false);
    this.encaissementOuvert.set(true);
  }

  protected ouvrirVente(): void {
    this.derniereVente.set(null);
    this.encaissementOuvert.set(false);
    this.venteOuverte.set(true);
  }

  protected venteEnregistree(resultat: VenteEnregistree): void {
    this.derniereVente.set(resultat);
    this.venteOuverte.set(false);
    this.ongletActif.set(3);
    this.inscription.reload();
  }

  protected async annulerVente(vente: VenteDocument): Promise<void> {
    await this.confirmation.demander(
      demandeAnnulationVente(vente, async (motif) => {
        this.inscription.set(await this.inscriptionsApi.annulerVente(this.id(), vente.id, motif));
        this.derniereVente.set(null);
      }),
    );
  }

  protected async annulerPaiement(paiement: Paiement): Promise<void> {
    await this.confirmation.demander(
      demandeAnnulationPaiement(paiement, async (motif) => {
        this.inscription.set(await this.inscriptionsApi.annulerPaiement(this.id(), paiement.id, motif));
        this.dernierPaiement.set(null);
      }),
    );
  }

  protected creneauChange(inscription: Inscription): void {
    this.inscription.set(inscription);
    this.changementOuvert.set(false);
  }

  /** « Prix du niveau » devient « Prix de la préparation » pour un examen. */
  protected nomEcheance(e: Echeance, i: Inscription): string {
    return i.examen && e.type === 'PrixNiveau' ? 'Prix de la préparation' : libelleEcheance(e);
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
