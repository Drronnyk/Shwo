import type { Impaye, TypeEcheance } from '../../core/modeles';
import type { TonPastille } from '../../shared/ui/pastille';

/** Les ordres proposés à l'écran : qui relancer d'abord. */
export type CleTri = 'retard' | 'montant' | 'nom';

/** Au-delà d'un mois, le retard passe du jaune au rouge. */
const SEUIL_ALERTE_EN_JOURS = 30;

const COMPARAISONS: Record<CleTri, (a: Impaye, b: Impaye) => number> = {
  retard: (a, b) => b.joursDeRetard - a.joursDeRetard || b.montantEnRetard - a.montantEnRetard,
  montant: (a, b) => b.montantEnRetard - a.montantEnRetard || b.joursDeRetard - a.joursDeRetard,
  nom: (a, b) => a.nom.localeCompare(b.nom, 'fr') || a.prenom.localeCompare(b.prenom, 'fr'),
};

/** Renvoie une nouvelle liste triée : celle reçue de l'API reste intacte. */
export const trierImpayes = (dossiers: readonly Impaye[], cle: CleTri): Impaye[] => [...dossiers].sort(COMPARAISONS[cle]);

export const libelleRetard = (jours: number): string => `${jours} ${jours > 1 ? 'jours' : 'jour'}`;

export const tonRetard = (jours: number): TonPastille => (jours >= SEUIL_ALERTE_EN_JOURS ? 'alerte' : 'attente');

/**
 * Ce qu'on réclame, en mots : les frais d'inscription (dus dès le début), le solde du niveau
 * (dû à la fin du niveau), ou les deux. Les mensualités ne viennent que des inscriptions d'avant le prix par niveau.
 */
export const motifRetard = (types: readonly TypeEcheance[]): string => {
  const frais = types.includes('FraisInscription');
  const mensualites = types.filter((t) => t === 'Mensualite').length;
  if (mensualites > 0) {
    const ancien = mensualites > 1 ? `${mensualites} mensualités de l’ancien tarif` : 'mensualité de l’ancien tarif';
    return frais ? `Frais et ${ancien}` : ancien.charAt(0).toUpperCase() + ancien.slice(1);
  }
  if (types.includes('PrixNiveau')) return frais ? 'Frais et solde du niveau' : 'Solde du niveau';
  return 'Frais d’inscription';
};

/** L'accord de « dû » : « dues » quand on ne réclame que des mensualités, « dus » sinon (frais, ou frais et mensualités). */
export const accordDu = (types: readonly TypeEcheance[]): string =>
  types.length > 0 && types.every((t) => t === 'Mensualite') ? 'dues' : 'dus';
