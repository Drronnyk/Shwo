import { DocumentVendu, Langue } from '../../core/modeles';
import type { TonPastille } from '../../shared/ui/pastille';

/** En dessous, la secrétaire est prévenue qu'il faut recommander. */
export const SEUIL_STOCK_BAS = 5;

/** Les exemplaires d'un document dans un site (zéro s'il n'en a jamais reçu). */
export const quantiteDans = (document: DocumentVendu, siteId: string | null): number =>
  siteId ? (document.stocks.find((s) => s.siteId === siteId)?.quantite ?? 0) : 0;

/** Ce que dit le stock d'un site, en mots et en couleur : la couleur n'est jamais la seule information. */
export const etatStock = (quantite: number): { libelle: string; ton: TonPastille } =>
  quantite === 0
    ? { libelle: 'Épuisé', ton: 'alerte' }
    : quantite < SEUIL_STOCK_BAS
      ? { libelle: 'Stock bas', ton: 'attente' }
      : { libelle: 'En stock', ton: 'actif' };

/** « 1 exemplaire », « 12 exemplaires », « Aucun exemplaire ». */
export const exemplaires = (quantite: number): string =>
  quantite === 0 ? 'Aucun exemplaire' : `${quantite} exemplaire${quantite > 1 ? 's' : ''}`;

/** « Allemand A1 », « Allemand », ou « Tous niveaux, toutes langues » pour un document général. */
export const rattachement = (document: Pick<DocumentVendu, 'langueId' | 'niveau'>, langues: readonly Langue[]): string => {
  const langue = langues.find((l) => l.id === document.langueId);
  if (!langue) {
    return 'Document général';
  }
  return document.niveau ? `${langue.nom} ${document.niveau}` : langue.nom;
};

/** La recherche de la liste : dans le titre et la langue, sans tenir compte des accents ni des majuscules. */
export const correspond = (texte: string, ...champs: string[]): boolean => {
  const simplifier = (s: string): string => s.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();
  const cherche = simplifier(texte.trim());
  return cherche === '' || champs.some((c) => simplifier(c).includes(cherche));
};
