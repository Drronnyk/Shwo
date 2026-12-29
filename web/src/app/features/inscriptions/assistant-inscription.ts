import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, input, output, resource, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BookOpen, CircleAlert, CircleCheck, CreditCard, GraduationCap, Printer, Search, UserRoundPlus, UsersRound } from 'lucide';
import { ApprenantsApi } from '../../core/api/apprenants-api';
import { FicheOuverte } from '../../core/fiche-ouverte';
import { InscriptionsApi } from '../../core/api/inscriptions-api';
import { Inscription, LigneApprenant, PaiementEnregistre, VenteEnregistree } from '../../core/modeles';
import { Referentiel } from '../../core/referentiel';
import { FcfaPipe, TelephonePipe } from '../../shared/format/pipes';
import { ActionsPanneau } from '../../shared/ui/actions-panneau';
import { Bouton } from '../../shared/ui/bouton';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { Visage } from '../../shared/ui/visage';
import { FormulaireApprenant } from '../apprenants/formulaire-apprenant';
import { FormulaireEncaissement } from './formulaire-encaissement';
import { FormulaireInscription } from './formulaire-inscription';
import { FormulaireVente } from './formulaire-vente';
import { LivresCompris } from './livres-compris';

const DELAI_DE_FRAPPE = 250;

/**
 * « Nouvelle inscription », dans le volet de droite, en quatre onglets :
 * 1. Apprenant : on le cherche par nom ou téléphone dans le site (ou on va l'enregistrer s'il est nouveau).
 * 2. Cours : pour un client, sa fiche à compléter d'abord ; puis le formulaire d'inscription habituel, avec ce que coûtera le cours.
 * 3. Paiement : facultatif, le premier encaissement, puis le reçu.
 * 4. Manuels : facultatif, la vente comptant du manuel du cours (proposé en premier), sur la même facture s'il est réglé avec le cours.
 *    Un livre compris dans les frais s'y remet d'un clic.
 */
@Component({
  selector: 'shwo-assistant-inscription',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, RouterLink, FcfaPipe, TelephonePipe, ActionsPanneau, Bouton, Icone, PanneauFiche, Pastille, FormulaireApprenant, FormulaireInscription, FormulaireEncaissement,
    FormulaireVente, LivresCompris, Visage],
  templateUrl: './assistant-inscription.html',
  styleUrl: './assistant-inscription.scss',
})
export class AssistantInscription {
  readonly siteId = input.required<string>();
  readonly nomSite = input('');
  readonly fermer = output<void>();
  /**
   * Une inscription, un paiement ou une vente vient d'être enregistré : le registre derrière doit se recharger.
   * Pas « change » : l'événement natif change des champs remonterait jusqu'à l'hôte et se ferait passer pour lui.
   */
  readonly modifie = output<void>();

  private readonly fiche = inject(FicheOuverte);
  private readonly apprenantsApi = inject(ApprenantsApi);
  private readonly inscriptionsApi = inject(InscriptionsApi);
  protected readonly referentiel = inject(Referentiel);
  protected readonly icones = { alerte: CircleAlert, recherche: Search, nouveau: UserRoundPlus, ok: CircleCheck, imprimer: Printer, manuels: BookOpen };

  protected readonly onglet = signal('apprenant');
  protected readonly saisie = signal('');
  private readonly texte = signal('');
  private minuterie: ReturnType<typeof setTimeout> | undefined;
  protected readonly choisi = signal<LigneApprenant | null>(null);
  protected readonly inscriptionId = signal<string | null>(null);
  protected readonly paiement = signal<PaiementEnregistre | null>(null);
  protected readonly vente = signal<VenteEnregistree | null>(null);

  protected readonly onglets = computed<OngletFiche[]>(() => [
    { cle: 'apprenant', libelle: '1. Apprenant', icone: UsersRound, desactive: !!this.inscriptionId() },
    { cle: 'cours', libelle: '2. Cours', icone: GraduationCap, desactive: !this.choisi() || !!this.inscriptionId() },
    { cle: 'paiement', libelle: '3. Paiement', icone: CreditCard, desactive: !this.inscriptionId() },
    { cle: 'manuels', libelle: '4. Manuels', icone: BookOpen, desactive: !this.inscriptionId() },
  ]);

  /** Les apprenants du site qui répondent à la recherche ; les 15 premiers par ordre alphabétique. */
  protected readonly apprenants = resource({
    params: () => ({ siteId: this.siteId(), q: this.texte().trim() || undefined, page: 1, taille: 15 }),
    loader: ({ params }) => this.apprenantsApi.lister(params),
  });

  /** La fiche d'un client choisi : incomplète, elle se remplit avant de passer au cours. */
  protected readonly client = resource({
    params: () => (this.choisi()?.situation === 'Client' ? this.choisi()!.id : undefined),
    loader: ({ params }) => this.apprenantsApi.obtenir(params),
  });
  protected readonly ficheACompleter = computed(() => {
    const profil = this.client.hasValue() ? this.client.value().profil : null;
    return !!profil && !(profil.piece && profil.etatCivil);
  });

  /** L'inscription créée : ce qui reste à payer préremplit le premier paiement. */
  protected readonly inscription = resource({
    params: () => this.inscriptionId() ?? undefined,
    loader: ({ params }) => this.inscriptionsApi.obtenir(params),
  });

  /** Le paiement qu'on vient de faire, relu dans le dossier : le manuel réglé avec lui rejoint sa facture. */
  protected readonly paiementDuCours = computed(
    () => (this.inscription.hasValue() ? this.inscription.value().paiements?.find((p) => p.id === this.paiement()?.paiementId) : null) ?? null,
  );

  protected readonly livresCompris = computed(() => (this.inscription.hasValue() ? (this.inscription.value().livresCompris ?? []) : []));
  protected readonly idsCompris = computed(() => this.livresCompris().map((l) => l.documentId));
  /** Avec un livre compris, la vente d'un autre manuel ne s'ouvre qu'à la demande. */
  protected readonly venteOuverte = signal(false);

  constructor() {
    inject(DestroyRef).onDestroy(() => clearTimeout(this.minuterie));
  }

  protected taper(evenement: Event): void {
    this.saisie.set((evenement.target as HTMLInputElement).value);
    clearTimeout(this.minuterie);
    this.minuterie = setTimeout(() => this.texte.set(this.saisie()), DELAI_DE_FRAPPE);
  }

  /** La personne n'a pas encore de fiche : on la crée d'abord, dans son propre panneau. */
  protected nouvelApprenant(): void {
    this.fiche.creer('apprenant');
    this.fermer.emit();
  }

  protected passerAuCours(): void {
    if (this.choisi()) {
      this.onglet.set('cours');
    }
  }

  protected inscrite(id: string): void {
    this.inscriptionId.set(id);
    this.onglet.set('paiement');
    this.modifie.emit();
  }

  protected paiementEnregistre(resultat: PaiementEnregistre): void {
    this.paiement.set(resultat);
    this.inscription.reload();
    this.modifie.emit();
  }

  protected livreModifie(inscription: Inscription): void {
    this.inscription.set(inscription);
    this.modifie.emit();
  }

  /** « Plus tard » pour le paiement : s'il y a un livre à remettre, il attend à l'étape suivante. */
  protected payerPlusTard(): void {
    if (this.livresCompris().length > 0) {
      this.onglet.set('manuels');
    } else {
      this.fermer.emit();
    }
  }

  protected quitterVente(): void {
    if (this.livresCompris().length > 0) {
      this.venteOuverte.set(false);
    } else {
      this.onglet.set('paiement');
    }
  }

  protected venteEnregistree(resultat: VenteEnregistree): void {
    this.vente.set(resultat);
    this.modifie.emit();
  }

  /** Recommencer pour un autre apprenant, sans fermer le volet. */
  protected recommencer(): void {
    this.choisi.set(null);
    // Un client vient peut-être de devenir apprenant.
    this.apprenants.reload();
    this.inscriptionId.set(null);
    this.paiement.set(null);
    this.vente.set(null);
    this.venteOuverte.set(false);
    this.onglet.set('apprenant');
  }
}
