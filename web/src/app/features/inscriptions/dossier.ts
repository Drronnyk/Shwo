import { ChangeDetectionStrategy, Component, LOCALE_ID, computed, inject, input, resource, signal } from '@angular/core';
import { DatePipe, formatDate } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import {
  ArrowLeft, CalendarClock, CircleAlert, CircleCheck, ClipboardList, Printer, Receipt, UserRound, Wallet,
} from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { lireProbleme } from '../../core/api/problemes';
import { Echeance, ModePaiement, PaiementEnregistre } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { formaterFcfa } from '../../shared/format/fcfa';
import { libelleEcheance, libelleMode, libelleStatut, nomComplet, tonStatut } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { Onglet, Onglets } from '../../shared/ui/onglets';
import { Pastille } from '../../shared/ui/pastille';

const MODES: { valeur: ModePaiement; libelle: string }[] = [
  { valeur: 'Especes', libelle: 'Espèces' },
  { valeur: 'OrangeMoney', libelle: 'Orange Money' },
  { valeur: 'MtnMobileMoney', libelle: 'MTN MoMo' },
];

/**
 * Le dossier d'une inscription, au guichet : ce qui est dû, ce qui est payé, et l'encaissement.
 * Chaque onglet résume son contenu dans sa ligne de détail, calculée à partir des vraies données.
 */
@Component({
  selector: 'shwo-dossier-inscription',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule, RouterLink, DatePipe, FcfaPipe, TelephonePipe, Bouton, Champ, Icone, Montant, Onglet, Onglets, Pastille,
  ],
  templateUrl: './dossier.html',
  styleUrl: './dossier.scss',
})
export class DossierInscription {
  readonly id = input.required<string>();
  /** ?nouvelle=1 juste après l'inscription. */
  readonly nouvelle = input<string>();

  private readonly inscriptionsApi = inject(InscriptionsApi);
  private readonly apprenantsApi = inject(ApprenantsApi);
  private readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  private readonly locale = inject(LOCALE_ID);

  protected readonly icones = {
    retour: ArrowLeft, alerte: CircleAlert, ok: CircleCheck, encaisser: Wallet, imprimer: Printer,
    situation: ClipboardList, echeances: CalendarClock, paiements: Receipt, apprenant: UserRound,
  };
  protected readonly modes = MODES;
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
    const prochaine = i.prochaineDateEcheance ? `, prochaine échéance le ${this.date(i.prochaineDateEcheance, 'd MMMM')}` : '';
    return `Reste ${formaterFcfa(i.resteAPayer)} FCFA${prochaine}`;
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
  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  protected readonly erreurEncaissement = signal<string | null>(null);
  protected readonly dernierPaiement = signal<PaiementEnregistre | null>(null);

  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    montant: [null as number | null, [Validators.required, Validators.min(1)]],
    mode: ['Especes' as ModePaiement],
    reference: ['', Validators.maxLength(50)],
  });
  protected readonly mode = signal<ModePaiement>('Especes');
  protected readonly mobileMoney = computed(() => this.mode() !== 'Especes');

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
    this.formulaire.controls.mode.valueChanges.subscribe((m) => this.mode.set(m));
  }

  protected echeanceTon(e: Echeance): 'actif' | 'alerte' | 'attente' {
    return e.estSoldee ? 'actif' : e.enRetard ? 'alerte' : 'attente';
  }

  protected ouvrirEncaissement(): void {
    this.dernierPaiement.set(null);
    this.erreurEncaissement.set(null);
    this.tentee.set(false);
    this.formulaire.reset({ montant: this.inscription.value()?.resteAPayer || null, mode: 'Especes', reference: '' });
    this.encaissementOuvert.set(true);
  }

  protected erreurMontant(): string | null {
    const champ = this.formulaire.controls.montant;
    if (!this.tentee() || champ.valid) return null;
    return champ.hasError('required') ? 'Saisissez le montant reçu.' : 'Le montant doit être supérieur à zéro.';
  }

  protected erreurReference(): string | null {
    if (!this.tentee() || !this.mobileMoney()) return null;
    return this.formulaire.controls.reference.value.trim()
      ? null
      : 'Recopiez la référence du SMS de confirmation : elle permet de retrouver la transaction.';
  }

  protected async encaisser(): Promise<void> {
    this.tentee.set(true);
    this.erreurEncaissement.set(null);
    if (this.formulaire.invalid || this.erreurReference()) return;

    const { montant, mode, reference } = this.formulaire.getRawValue();
    if (montant === null) return;
    if (!Number.isInteger(montant)) {
      this.erreurEncaissement.set('Le FCFA n’a pas de centimes : saisissez un nombre entier.');
      return;
    }

    this.envoi.set(true);
    try {
      const resultat = await this.inscriptionsApi.encaisser(this.id(), {
        montant,
        mode,
        reference: mode === 'Especes' ? null : reference.trim(),
      });
      this.dernierPaiement.set(resultat);
      this.encaissementOuvert.set(false);
      this.inscription.reload();
    } catch (e) {
      const probleme = lireProbleme(e);
      this.erreurEncaissement.set(probleme.detail ?? probleme.title);
    } finally {
      this.envoi.set(false);
    }
  }

  private date(iso: string, format: string): string {
    return formatDate(iso, format, this.locale);
  }
}
