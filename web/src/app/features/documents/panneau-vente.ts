import { ChangeDetectionStrategy, Component, DestroyRef, computed, effect, inject, input, output, resource, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { BookOpen, CircleAlert, FileText, Search, UserRound, UserRoundPlus, Wallet } from 'lucide';
import { EncaissementsApi } from '../../core/api/encaissements-api';
import { lireProbleme } from '../../core/api/problemes';
import { VentesApi } from '../../core/api/ventes-api';
import { EnvoiPerdu, EnvoiVerifie } from '../../core/envoi-verifie';
import { Acheteur, DocumentVendu, LigneEncaissement, NouvelleVenteComptoir, Site } from '../../core/modeles';
import { MoyensPaiement, demandeReference, erreurDeReference, exempleReference } from '../../core/moyens-paiement';
import { Notifications } from '../../core/notifications';
import { surveillerReferencePartagee } from '../../core/reference-partagee';
import { Referentiel } from '../../core/referentiel';
import { libelleMode } from '../../shared/format/libelles';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { Montant } from '../../shared/ui/montant';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { Visage } from '../../shared/ui/visage';
import { lienRecuComptoir } from '../encaissements/lien-recu';
import { FormulaireClient } from './formulaire-client';
import { QUANTITE_MAX_VENTE, correspond, erreurDeQuantite, exemplaires, quantiteDans, rattachement } from './stock';

const DELAI_DE_FRAPPE = 300;

type Etape = 'document' | 'client' | 'facturation' | 'encaissement';

/**
 * « Vendre un document », sans inscription, en quatre étapes : le livre, le client (un apprenant du site, ou une personne
 * enregistrée sur place), la facturation, puis l'encaissement, qui ouvre l'aperçu du reçu.
 */
@Component({
  selector: 'shwo-panneau-vente',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ActionsPanneau, Bouton, Champ, Chargement, FcfaPipe, FormulaireClient, Icone, Montant, PanneauFiche, Pastille, ReactiveFormsModule,
    SuiviSaisie, TelephonePipe, Visage,
  ],
  templateUrl: './panneau-vente.html',
  styleUrl: './panneau-vente.scss',
})
export class PanneauVente {
  readonly site = input.required<Site>();
  /** Tout le catalogue ; seuls les documents en vente sont proposés. */
  readonly documents = input.required<readonly DocumentVendu[]>();
  readonly fermer = output<void>();
  /** Une vente refusée : le stock a pu changer à un autre guichet, la liste doit se recharger. */
  readonly stockPerime = output<void>();

  private readonly ventesApi = inject(VentesApi);
  private readonly encaissementsApi = inject(EncaissementsApi);
  private readonly envoiVerifie = inject(EnvoiVerifie);
  private readonly notifications = inject(Notifications);
  private readonly moyens = inject(MoyensPaiement);
  private readonly routeur = inject(Router);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, recherche: Search, nouveau: UserRoundPlus };
  protected readonly libelleMode = libelleMode;
  protected readonly exemplaires = exemplaires;
  protected readonly rattachement = rattachement;
  protected readonly modes = this.moyens.acceptes;

  protected readonly etape = signal<string>('document' satisfies Etape);
  protected readonly etapes = computed<OngletFiche[]>(() => [
    { cle: 'document', libelle: '1. Document', icone: BookOpen },
    { cle: 'client', libelle: '2. Client', icone: UserRound, desactive: !this.document() },
    { cle: 'facturation', libelle: '3. Facturation', icone: FileText, desactive: !this.document() || !this.acheteur() },
    { cle: 'encaissement', libelle: '4. Encaissement', icone: Wallet, desactive: !this.pretAEncaisser() },
  ]);

  // ─── 1. Le document ──────────────────────────────────────────────────────────────────────
  protected readonly filtre = signal('');
  private readonly documentId = signal<string | null>(null);
  protected readonly enVente = computed(() =>
    this.documents()
      .filter((d) => d.actif)
      .map((document) => ({ document, quantite: quantiteDans(document, this.site().id) }))
      // Les épuisés restent visibles, à la fin : on sait qu'ils existent et qu'il faut en recommander.
      .sort((a, b) => Number(b.quantite > 0) - Number(a.quantite > 0) || a.document.titre.localeCompare(b.document.titre, 'fr')),
  );
  protected readonly affiches = computed(() =>
    this.enVente().filter((p) => correspond(this.filtre(), p.document.titre, rattachement(p.document, this.referentiel.langues()))),
  );
  protected readonly choisi = computed(() => this.enVente().find((p) => p.document.id === this.documentId() && p.quantite > 0) ?? null);
  protected readonly document = computed(() => this.choisi()?.document ?? null);

  // ─── 2. Le client ────────────────────────────────────────────────────────────────────────
  protected readonly acheteur = signal<Acheteur | null>(null);
  protected readonly creation = signal(false);
  protected readonly saisie = signal('');
  private readonly texte = signal('');
  private minuterie: ReturnType<typeof setTimeout> | undefined;
  protected readonly acheteurs = resource({
    params: () => ({ siteId: this.site().id, texte: this.texte() }),
    loader: ({ params }) => this.ventesApi.acheteurs(params.siteId, params.texte),
  });
  protected readonly erreurAcheteurs = computed(() => {
    const erreur = this.acheteurs.error();
    return erreur ? lireProbleme(erreur).title : null;
  });

  // ─── 3 et 4. La facturation et l'encaissement ────────────────────────────────────────────
  protected readonly formulaire = inject(FormBuilder).nonNullable.group({
    quantite: [1 as number | null],
    mode: [this.modes()[0]],
    reference: [''],
  });
  protected readonly partagee = surveillerReferencePartagee(this.formulaire.controls);
  private readonly valeurs = toSignal(this.formulaire.valueChanges, { initialValue: this.formulaire.getRawValue() });
  private readonly mode = computed(() => this.valeurs().mode ?? this.modes()[0]);
  protected readonly avecReference = computed(() => demandeReference(this.mode()));
  protected readonly exempleReference = computed(() => exempleReference(this.mode()));
  protected readonly quantiteMax = computed(() => Math.min(this.choisi()?.quantite ?? 0, QUANTITE_MAX_VENTE));
  protected readonly erreurQuantite = computed(() => erreurDeQuantite(this.valeurs().quantite ?? null, this.choisi()?.quantite ?? 0));
  protected readonly total = computed(() => (this.erreurQuantite() ? 0 : (this.document()?.prix ?? 0) * (this.valeurs().quantite ?? 0)));
  private readonly pretAEncaisser = computed(() => !!this.document() && !!this.acheteur() && !this.erreurQuantite());

  protected readonly envoi = signal(false);
  protected readonly tentee = signal(false);
  protected readonly erreur = signal<string | null>(null);
  /** Le panneau a pu être fermé pendant qu'on attendait le retour de la connexion. */
  private quitte = false;

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.quitte = true;
      clearTimeout(this.minuterie);
    });
    void this.moyens.actualiser();
    // Le mode choisi vient d'être désactivé : on passe au premier qui reste.
    effect(() => {
      if (!this.modes().includes(this.mode())) this.formulaire.controls.mode.setValue(this.modes()[0]);
    });
    // Le livre choisi s'est épuisé entre-temps : on revient le choisir, plutôt que de laisser un panneau vide.
    effect(() => {
      if (!this.document() && this.etape() !== 'document') this.etape.set('document');
    });
  }

  protected choisirDocument(id: string): void {
    this.documentId.set(id);
  }

  protected filtrer(evenement: Event): void {
    this.filtre.set((evenement.target as HTMLInputElement).value);
  }

  protected chercher(evenement: Event): void {
    this.saisie.set((evenement.target as HTMLInputElement).value);
    clearTimeout(this.minuterie);
    this.minuterie = setTimeout(() => this.texte.set(this.saisie().trim()), DELAI_DE_FRAPPE);
  }

  protected clientCree(client: Acheteur): void {
    this.creation.set(false);
    this.acheteur.set(client);
    this.acheteurs.reload();
    this.etape.set('facturation');
  }

  protected erreurReference(): string | null {
    return this.tentee() ? erreurDeReference(this.mode(), this.formulaire.controls.reference.value) : null;
  }

  protected async encaisser(): Promise<void> {
    this.tentee.set(true);
    this.erreur.set(null);
    const document = this.document();
    const acheteur = this.acheteur();
    if (!document || !acheteur || !this.pretAEncaisser() || this.erreurReference() || this.envoi()) return;

    const { quantite, mode, reference } = this.formulaire.getRawValue();
    this.envoi.set(true);
    try {
      const vente = await this.enregistrer(document, acheteur, {
        siteId: this.site().id,
        documentId: document.id,
        apprenantId: acheteur.id,
        quantite: quantite!,
        mode,
        reference: demandeReference(mode) ? reference.trim() : null,
        ...(this.partagee.avertissement() && { referencePartagee: true }),
      });
      this.notifications.afficher(`Vente enregistrée. Reçu ${vente.numeroRecu}.`);
      if (!this.quitte) void this.routeur.navigate(lienRecuComptoir(vente.venteId));
    } catch (e) {
      if (e instanceof EnvoiPerdu) {
        const message = 'La vente n’a pas été enregistrée à cause de la coupure. Vous pouvez la refaire.';
        this.erreur.set(message);
        if (this.quitte) this.notifications.afficher(message, 'erreur');
        return;
      }
      const probleme = lireProbleme(e);
      if (this.partagee.aConfirmer(probleme)) return;
      this.erreur.set(probleme.detail ?? probleme.title);
      if (!this.quitte) this.stockPerime.emit();
    } finally {
      this.envoi.set(false);
    }
  }

  /** Comme pour un paiement : après une coupure, on cherche la vente dans la caisse avant de laisser recommencer. */
  private enregistrer(
    document: DocumentVendu, acheteur: Acheteur, vente: NouvelleVenteComptoir,
  ): Promise<{ venteId: string; numeroRecu: string }> {
    return this.envoiVerifie.executer<LigneEncaissement & { id: string }, { venteId: string; numeroRecu: string }>({
      lire: async (attendreLeRetour) =>
        (await this.encaissementsApi.lister({ siteId: vente.siteId, taille: 50 }, { attendreLeRetour })).lignes
          .map((l) => ({ ...l, id: l.paiementId })),
      envoyer: () => this.ventesApi.vendre(vente),
      estLeMeme: (l) =>
        !l.inscriptionId && l.document === document.titre && l.quantite === vente.quantite && l.mode === vente.mode
        && (l.reference ?? null) === vente.reference && l.apprenantId === vente.apprenantId,
      retrouver: (l) => ({ venteId: l.paiementId, numeroRecu: l.numeroRecu }),
      interrompu: () =>
        this.erreur.set('Connexion coupée pendant la vente. Ne la refaites pas : Shwo vérifie dès le retour si elle est passée.'),
    });
  }
}
