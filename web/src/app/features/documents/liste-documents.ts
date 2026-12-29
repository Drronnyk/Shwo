import { ChangeDetectionStrategy, Component, computed, inject, resource, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { BookOpen, CircleAlert, Eye, PackageMinus, PackageX, Pencil, Plus, Power, RefreshCw, RotateCcw, Search, ShoppingBag } from 'lucide';
import type { IconNode } from 'lucide';
import { DocumentsApi } from '../../core/api/documents-api';
import { lireProbleme } from '../../core/api/problemes';
import { DocumentVendu } from '../../core/modeles';
import { Notifications } from '../../core/notifications';
import { Referentiel } from '../../core/referentiel';
import { Session } from '../../core/session';
import { SiteCourant } from '../../core/site-courant';
import { Bouton } from '../../shared/ui/bouton';
import { BoutonFiltres } from '../../shared/ui/bouton-filtres';
import { Chargement } from '../../shared/ui/chargement';
import { Icone } from '../../shared/ui/icone';
import { PhotoFiche } from '../../shared/ui/photo-fiche';
import { MenuLigne } from '../../shared/ui/menu-ligne';
import { Montant } from '../../shared/ui/montant';
import { PanneauFiche } from '../../shared/ui/panneau-fiche';
import { Pastille } from '../../shared/ui/pastille';
import { FicheDocument } from './fiche-document';
import { FormulaireDocument } from './formulaire-document';
import { PanneauVente } from './panneau-vente';
import { correspond, etatStock, exemplaires, quantiteDans, rattachement } from './stock';

/** Ce que l'on regarde : une vue par indicateur. */
type Vue = 'EnVente' | 'StockBas' | 'Epuises' | 'Retires';

const INDICATEURS: { vue: Vue; libelle: string; icone: IconNode; ton: 'neutre' | 'ocre' | 'rouge' }[] = [
  { vue: 'EnVente', libelle: 'En vente', icone: BookOpen, ton: 'neutre' },
  { vue: 'StockBas', libelle: 'Stock bas', icone: PackageMinus, ton: 'ocre' },
  { vue: 'Epuises', libelle: 'Épuisés', icone: PackageX, ton: 'rouge' },
  { vue: 'Retires', libelle: 'Retirés', icone: Power, ton: 'neutre' },
];

/**
 * L'onglet Documents (directeur et secrétaire) : les manuels et documents vendus par le centre, sur le modèle des
 * autres listes, avec leur stock sur le site où l'on travaille. Un clic sur le titre ouvre la fiche ;
 * « Vendre un document » ouvre la vente à qui n'a pas de dossier. Le directeur la trouve dans « Actions », avec
 * « Nouveau document » ; la secrétaire, qui n'a que la vente, garde un bouton direct.
 */
@Component({
  selector: 'shwo-liste-documents',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [Chargement, FormsModule, Bouton, BoutonFiltres, Icone, MenuLigne, Montant, PanneauFiche, Pastille, FicheDocument, FormulaireDocument, PanneauVente, PhotoFiche],
  templateUrl: './liste-documents.html',
})
export class ListeDocuments {
  private readonly api = inject(DocumentsApi);
  private readonly notifications = inject(Notifications);
  private readonly session = inject(Session);
  protected readonly referentiel = inject(Referentiel);
  protected readonly siteCourant = inject(SiteCourant);
  protected readonly icones = {
    nouveau: Plus, vendre: ShoppingBag, actualiser: RefreshCw, alerte: CircleAlert, recherche: Search, reinitialiser: RotateCcw, voir: Eye, modifier: Pencil,
  };
  protected readonly indicateurs = INDICATEURS;
  protected readonly vues = INDICATEURS;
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
  protected readonly langue = signal('');
  /** Vide : tous les documents en vente. */
  protected readonly vue = signal<Vue | ''>('');
  protected readonly filtresActifs = computed(() => !!this.recherche().trim() || !!this.langue() || !!this.vue());

  protected readonly site = computed(() => this.referentiel.sites().find((s) => s.id === this.siteCourant.id()) ?? null);

  protected readonly documents = computed(() => {
    const charges = this.catalogue.hasValue() ? this.catalogue.value() : [];
    const retouches = this.retouches();
    const connus = new Set(charges.map((d) => d.id));
    return [...charges.map((d) => retouches.get(d.id) ?? d), ...[...retouches.values()].filter((d) => !connus.has(d.id))];
  });

  protected readonly lignes = computed(() => {
    const langues = this.referentiel.langues();
    const vue = this.vue();
    return this.documents()
      .map((document) => {
        const quantite = quantiteDans(document, this.siteCourant.id());
        return {
          document,
          quantite,
          etat: etatStock(quantite),
          rattachement: rattachement(document, langues),
          drapeau: langues.find((l) => l.id === document.langueId)?.drapeau ?? null,
        };
      })
      .filter((l) => (vue ? this.dansLaVue(vue, l.document) : l.document.actif))
      .filter((l) => !this.langue() || l.document.langueId === this.langue())
      .filter((l) => correspond(this.recherche(), l.document.titre, l.rattachement))
      .sort((a, b) => a.document.titre.localeCompare(b.document.titre, 'fr'));
  });

  protected readonly ouvert = signal<string | null>(null);
  protected readonly documentOuvert = computed(() => this.documents().find((d) => d.id === this.ouvert()) ?? null);
  protected readonly edition = signal(false);
  protected readonly creation = signal(false);
  protected readonly vente = signal(false);
  protected readonly venteOuvrable = computed(() => !!this.site() && this.catalogue.hasValue());

  constructor() {
    void this.referentiel.charger().catch(() => undefined);
  }

  /** Le chiffre d'un indicateur : celui du site entier, quels que soient les filtres. */
  protected nombre(vue: Vue): number {
    return this.documents().filter((d) => this.dansLaVue(vue, d)).length;
  }

  private dansLaVue(vue: Vue, document: DocumentVendu): boolean {
    if (vue === 'Retires' || !document.actif) {
      return vue === 'Retires' && !document.actif;
    }
    return vue === 'EnVente' || etatStock(quantiteDans(document, this.siteCourant.id())).ton === (vue === 'Epuises' ? 'alerte' : 'attente');
  }

  protected reinitialiser(): void {
    this.recherche.set('');
    this.langue.set('');
    this.vue.set('');
  }

  protected voir(id: string, edition = false): void {
    this.edition.set(edition);
    this.ouvert.set(id);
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
    this.voir(document.id);
    this.notifications.afficher(`« ${document.titre} » ajouté au catalogue.`);
  }
}
