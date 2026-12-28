import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, output, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BookOpen, CircleAlert, History, Package, PackagePlus, Pencil, Power } from 'lucide';
import { DocumentsApi } from '../../core/api/documents-api';
import { DocumentVendu, SortiesSite } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { FcfaPipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Champ } from '../../shared/ui/champ';
import { Chargement } from '../../shared/ui/chargement';
import { Confirmation } from '../../shared/ui/confirmation';
import { Icone } from '../../shared/ui/icone';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { SuiviSaisie } from '../../shared/ui/saisie-en-cours';
import { FormulaireDocument } from './formulaire-document';
import { etatStock, exemplaires, libelleMouvement, quantiteDans, rattachement } from './stock';

/** Au-delà, c'est sûrement une faute de frappe (même limite que l'API). */
const QUANTITE_MAX = 10_000;

/**
 * La fiche d'un document, dans le volet de droite. Onglet Stock : le stock du site et l'entrée des exemplaires reçus.
 * Onglet Historique : ses mouvements. Onglet Informations : la fiche du catalogue, que seul le directeur modifie ou retire.
 */
@Component({
  selector: 'shwo-fiche-document',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Bouton, Champ, Chargement, DatePipe, FcfaPipe, FormsModule, FormulaireDocument, Icone, PanneauFiche, Pastille, SuiviSaisie],
  templateUrl: './fiche-document.html',
  styleUrl: './fiche-document.scss',
})
export class FicheDocument {
  readonly document = input.required<DocumentVendu>();
  /** Ouvre directement les informations en modification (le « Modifier » du menu ⋮). */
  readonly edition = input(false);
  readonly fermer = output<void>();
  /**
   * Le document a changé (stock, fiche, catalogue) : la liste derrière se met à jour.
   * Pas « change » : l'événement natif du même nom remonte des champs de saisie et se ferait passer pour un document.
   */
  readonly modifie = output<DocumentVendu>();

  private readonly api = inject(DocumentsApi);
  private readonly notifications = inject(Notifications);
  private readonly confirmation = inject(Confirmation);
  private readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  protected readonly siteCourant = inject(SiteCourant);
  protected readonly icones = { alerte: CircleAlert, modifier: Pencil, entree: PackagePlus, etat: Power };
  protected readonly etatStock = etatStock;
  protected readonly exemplaires = exemplaires;
  protected readonly libelleMouvement = libelleMouvement;
  protected readonly quantiteMax = QUANTITE_MAX;

  protected readonly estDirecteur = computed(() => this.session.utilisateur()?.role === 'Directeur');
  protected readonly onglet = linkedSignal<string>(() => (this.edition() ? 'informations' : 'stock'));
  protected readonly enEdition = linkedSignal(() => this.edition());
  protected readonly erreur = signal<string | null>(null);

  protected readonly onglets = computed<OngletFiche[]>(() => [
    { cle: 'stock', libelle: 'Stock', icone: Package },
    { cle: 'historique', libelle: 'Historique', icone: History },
    { cle: 'informations', libelle: 'Informations', icone: BookOpen },
  ]);

  protected readonly rattachement = computed(() => rattachement(this.document(), this.referentiel.langues()));
  protected readonly langue = computed(() => this.referentiel.langues().find((l) => l.id === this.document().langueId) ?? null);

  /** Le site où l'on travaille : le sien pour la secrétaire, celui choisi en haut de page pour le directeur. */
  protected readonly site = computed(() => this.referentiel.sites().find((s) => s.id === this.siteCourant.id()) ?? null);
  protected readonly quantite = computed(() => quantiteDans(this.document(), this.siteCourant.id()));

  /** Le directeur voit le stock de chaque site ; la secrétaire, seulement le sien (déjà affiché en grand). */
  protected readonly stocksParSite = computed(() =>
    this.estDirecteur()
      ? this.referentiel.sites().map((s) => ({ site: s, quantite: quantiteDans(this.document(), s.id) }))
      : [],
  );

  protected readonly peutMettreEnStock = computed(() => this.document().actif && this.site()?.actif !== false && this.site() !== null);
  protected quantiteSaisie: number | null = null;

  /** L'historique du stock : du site de la secrétaire, de tous les sites pour le directeur. */
  protected readonly mouvements = resource({
    params: () => ({ id: this.document().id, stocks: this.document().stocks }),
    loader: ({ params }) => this.api.mouvements(params.id, null),
  });
  /** Vendus et remis se comptent à part : les premiers sont en caisse, les seconds sont compris dans les frais. */
  private readonly sorties = resource({
    params: () => ({ id: this.document().id, stocks: this.document().stocks }),
    loader: ({ params }) => this.api.sorties(params.id),
  });
  protected sortiesDe(siteId: string | null): SortiesSite | null {
    if (!siteId || !this.sorties.hasValue()) return null;
    return this.sorties.value().find((s) => s.siteId === siteId) ?? { siteId, vendus: 0, remis: 0, aRemettre: 0 };
  }

  protected readonly nomSite = (id: string): string => this.referentiel.sites().find((s) => s.id === id)?.nom ?? 'Site supprimé';

  protected async mettreEnStock(): Promise<void> {
    const site = this.site();
    const quantite = Number(this.quantiteSaisie);
    this.erreur.set(null);
    if (!site) {
      return;
    }
    if (!Number.isInteger(quantite) || quantite < 1 || quantite > QUANTITE_MAX) {
      this.erreur.set(`Saisissez un nombre entier d’exemplaires, de 1 à ${QUANTITE_MAX.toLocaleString('fr-FR')}.`);
      return;
    }
    await this.confirmation.demander({
      operation: `ajouter ${exemplaires(quantite)} de « ${this.document().titre} » au stock de ${site.nom}`,
      consequence: 'Une entrée en stock ne se corrige pas ensuite.',
      bouton: 'Mettre en stock',
      faire: async () => {
        const document = await this.api.mettreEnStock(this.document().id, site.id, quantite);
        this.quantiteSaisie = null;
        this.notifications.afficher(
          `${exemplaires(quantite)} de « ${document.titre} » ${quantite > 1 ? 'ajoutés' : 'ajouté'} au stock de ${site.nom}.`,
        );
        this.modifie.emit(document);
      },
    });
  }

  protected modifier(): void {
    this.onglet.set('informations');
    this.enEdition.set(true);
  }

  protected enregistre(document: DocumentVendu): void {
    this.enEdition.set(false);
    this.notifications.afficher(`« ${document.titre} » enregistré.`);
    this.modifie.emit(document);
  }

  protected async changerCatalogue(): Promise<void> {
    const { id, titre, actif } = this.document();
    await this.confirmation.demander({
      operation: actif ? `retirer « ${titre} » du catalogue` : `remettre « ${titre} » en vente`,
      consequence: actif ? 'Il ne se vendra plus, sur aucun site. Son stock et ses ventes restent.' : undefined,
      bouton: actif ? 'Retirer' : 'Remettre en vente',
      danger: actif,
      faire: async () => {
        const document = await (actif ? this.api.retirer(id) : this.api.remettreEnVente(id));
        this.notifications.afficher(actif ? `« ${titre} » est retiré du catalogue.` : `« ${titre} » est de nouveau en vente.`);
        this.modifie.emit(document);
      },
    });
  }
}
