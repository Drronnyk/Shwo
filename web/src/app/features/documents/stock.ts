import { DocumentVendu, Langue, MouvementStock, Niveau } from '../../core/modeles';
import type { TonPastille } from '../../shared/ui/pastille';

/** En dessous, la secrétaire est prévenue qu'il faut recommander. */
export const SEUIL_STOCK_BAS = 5;

/** Au-delà, ce n'est plus une vente au guichet (la même limite que le serveur). */
export const QUANTITE_MAX_VENTE = 20;

/** Ce qui empêche de vendre cette quantité, ou null si elle convient. */
export const erreurDeQuantite = (quantite: number | null, enStock: number): string | null => {
  if (quantite === null || !Number.isInteger(quantite) || quantite < 1) return 'Saisissez un nombre entier d’exemplaires, au moins 1.';
  if (quantite > QUANTITE_MAX_VENTE) return `Au guichet, ${QUANTITE_MAX_VENTE} exemplaires au plus par vente.`;
  return quantite > enStock ? `Il n’en reste que ${enStock} dans le site.` : null;
};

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

/** Un document que l'on peut proposer à l'apprenant d'une inscription. */
export interface DocumentAVendre {
  document: DocumentVendu;
  /** Les exemplaires dans le site de l'inscription. */
  quantite: number;
  /** Le document du cours suivi : même langue et même niveau. */
  conseille: boolean;
  /** Un document d'une autre langue : proposé seulement à la demande. */
  autreLangue: boolean;
}

/**
 * Les documents à proposer pour une inscription : ceux du catalogue (pas les retirés), dans cet ordre :
 * le manuel du cours (même langue et niveau), puis la langue sans niveau, puis les autres niveaux de la langue,
 * puis les documents généraux, puis les autres langues. Un document épuisé reste dans la liste,
 * pour que la secrétaire sache qu'il existe et qu'il faut en recommander.
 */
export const aVendre = (
  catalogue: readonly DocumentVendu[],
  siteId: string,
  langueId: string,
  niveau: Niveau,
): DocumentAVendre[] => {
  const rang = (d: DocumentVendu): number =>
    d.langueId === langueId
      ? d.niveau === niveau ? 0 : d.niveau === null ? 1 : 2
      : d.langueId === null ? 3 : 4;
  return catalogue
    .filter((d) => d.actif)
    .map((d) => ({ document: d, quantite: quantiteDans(d, siteId), conseille: rang(d) === 0, autreLangue: rang(d) === 4 }))
    .sort((a, b) =>
      rang(a.document) - rang(b.document)
      || Number(b.quantite > 0) - Number(a.quantite > 0)
      || a.document.titre.localeCompare(b.document.titre, 'fr'));
};

/** Une ligne de l'historique : « +20 reçus », « −2 vendus », « +1 rendu (vente annulée) ». */
export const libelleMouvement = (m: Pick<MouvementStock, 'type' | 'quantite'>): { quantite: string; texte: string } => {
  const s = m.quantite > 1 ? 's' : '';
  switch (m.type) {
    case 'Vente':
      return { quantite: `−${m.quantite}`, texte: `vendu${s}` };
    case 'RetourVente':
      return { quantite: `+${m.quantite}`, texte: `rendu${s} (vente annulée)` };
    case 'Remise':
      return { quantite: `−${m.quantite}`, texte: 'remis, compris dans les frais' };
    case 'RetourRemise':
      return { quantite: `+${m.quantite}`, texte: `rendu${s} (remise annulée)` };
    default:
      return { quantite: `+${m.quantite}`, texte: `reçu${s}` };
  }
};
