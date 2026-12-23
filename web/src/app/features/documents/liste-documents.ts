import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BookOpen, CircleAlert, Plus, RefreshCw, Search } from 'lucide';
import { DocumentsApi } from '../../core/api/documents-api';
import { lireProbleme } from '../../core/api/problemes';
import { DocumentVendu } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { FcfaPipe } from '../../shared/format/pipes';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { OngletFiche, PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { FicheDocument } from './fiche-document';
import { FormulaireDocument } from './formulaire-document';
import { correspond, etatStock, exemplaires, quantiteDans, rattachement } from './stock';

/**
 * L'onglet Documents (directeur et secrétaire) : les manuels et documents vendus par le centre, une carte chacun,
 * avec leur stock sur le site où l'on travaille. Un clic ouvre la fiche (stock, historique, informations) ;
 * « Nouveau document » (directeur) ouvre le formulaire.
 */
@Component({
  selector: 'shwo-liste-documents',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [FormsModule, FcfaPipe, Bouton, Icone, PanneauFiche, Pastille, FicheDocument, FormulaireDocument],
  templateUrl: './liste-documents.html',
  styleUrl: './liste-documents.scss',
})
export class ListeDocuments {
  private readonly api = inject(DocumentsApi);
  private readonly notifications = inject(Notifications);
  private readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  protected readonly siteCourant = inject(SiteCourant);
  protected readonly icones = { nouveau: Plus, actualiser: RefreshCw, alerte: CircleAlert, recherche: Search };
  protected readonly etatStock = etatStock;
  protected readonly exemplaires = exemplaires;

  protected readonly estDirecteur = computed(() => this.session.utilisateur()?.role === 'Directeur');
  protected readonly catalogue = resource({ loader: () => this.api.lister() });
  /** La dernière version de chaque document modifié depuis le chargement : la liste suit sans tout recharger. */
  private readonly retouches = signal<ReadonlyMap<string, DocumentVendu>>(new Map());
  protected readonly erreur = computed(() => {
    const erreur = this.catalogue.error();
    return erreur ? lireProbleme(erreur).title : null;
  });

  protected readonly recherche = signal('');
  protected readonly voirRetires = signal(false);

  protected readonly site = computed(() => this.referentiel.sites().find((s) => s.id === this.siteCourant.id()) ?? null);

  private readonly documents = computed(() => {
    const charges = this.catalogue.hasValue() ? this.catalogue.value() : [];
    const retouches = this.retouches();
    const connus = new Set(charges.map((d) => d.id));
    return [...charges.map((d) => retouches.get(d.id) ?? d), ...[...retouches.values()].filter((d) => !connus.has(d.id))];
  });

  protected readonly cartes = computed(() => {
    const langues = this.referentiel.langues();
    const siteId = this.siteCourant.id();
    return this.documents()
      .map((document) => {
        const quantite = quantiteDans(document, siteId);
        return {
          document,
          quantite,
          etat: etatStock(quantite),
          rattachement: rattachement(document, langues),
          drapeau: langues.find((l) => l.id === document.langueId)?.drapeau ?? null,
        };
      })
      .filter((c) => (this.voirRetires() || c.document.actif) && correspond(this.recherche(), c.document.titre, c.rattachement))
      .sort((a, b) => Number(b.document.actif) - Number(a.document.actif) || a.document.titre.localeCompare(b.document.titre, 'fr'));
  });

  protected readonly enVente = computed(() => this.documents().filter((d) => d.actif));
  protected readonly retires = computed(() => this.documents().length - this.enVente().length);
  /** Les documents en vente épuisés ou presque sur ce site : à recommander. */
  protected readonly aRecommander = computed(
    () => this.enVente().filter((d) => etatStock(quantiteDans(d, this.siteCourant.id())).ton !== 'actif').length,
  );

  /** « 4 en vente, dont 1 à recommander. » */
  protected readonly resume = computed(() => {
    const enVente = this.enVente().length;
    const aRecommander = this.aRecommander();
    return `${enVente} en vente${aRecommander > 0 ? `, dont ${aRecommander} à recommander` : ''}.`;
  });

  protected readonly ouvert = signal<string | null>(null);
  protected readonly documentOuvert = computed(() => this.documents().find((d) => d.id === this.ouvert()) ?? null);
  protected readonly creation = signal(false);
  protected readonly ongletCreation = signal('informations');
  protected readonly ongletsCreation: OngletFiche[] = [{ cle: 'informations', libelle: 'Informations', icone: BookOpen }];

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  protected actualiser(): void {
    this.retouches.set(new Map());
    this.catalogue.reload();
  }

  protected retenir(document: DocumentVendu): void {
    this.retouches.update((m) => new Map(m).set(document.id, document));
  }

  protected documentCree(document: DocumentVendu): void {
    this.retenir(document);
    this.creation.set(false);
    this.ouvert.set(document.id);
    this.notifications.afficher(`« ${document.titre} » ajouté au catalogue. Mettez-le en stock dans l’onglet Stock.`);
  }
}
