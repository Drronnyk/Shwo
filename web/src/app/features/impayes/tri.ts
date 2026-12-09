import type { Impaye } from '../../core/modeles';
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
