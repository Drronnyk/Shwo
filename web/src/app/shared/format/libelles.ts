import type { Echeance, MentionsLegales, ModePaiement, Role, StatutInscription } from '../../core/modeles';
import type { TonPastille } from '../ui/pastille';

/**
 * Les mots de l'interface pour les valeurs de l'API. Regroupés ici pour que la version anglaise
 * s'ajoute plus tard sans toucher aux écrans.
 */

const MODES: Record<ModePaiement, string> = {
  Especes: 'Espèces',
  OrangeMoney: 'Orange Money',
  MtnMobileMoney: 'MTN MoMo',
  VirementBancaire: 'Virement bancaire',
};

const STATUTS: Record<StatutInscription, { libelle: string; ton: TonPastille }> = {
  Active: { libelle: 'Active', ton: 'actif' },
  Suspendue: { libelle: 'Suspendue', ton: 'attente' },
  Terminee: { libelle: 'Terminée', ton: 'neutre' },
};

/** « d'anglais », « de français ». */
export const deLangue = (nom: string): string => (/^[aeiouyéèêh]/i.test(nom) ? `d’${nom.toLowerCase()}` : `de ${nom.toLowerCase()}`);

/** « Agrément n° 123 · Contribuable n° M0123 », sans les numéros que le centre n'a pas saisis. */
export const libelleMentionsLegales = (centre: MentionsLegales): string =>
  [
    centre.numeroAgrement && `Agrément n° ${centre.numeroAgrement}`,
    centre.numeroContribuable && `Contribuable n° ${centre.numeroContribuable}`,
  ]
    .filter(Boolean)
    .join(' · ');

export const libelleMode = (mode: ModePaiement): string => MODES[mode];

export const libelleStatut = (statut: StatutInscription): string => STATUTS[statut].libelle;

export const tonStatut = (statut: StatutInscription): TonPastille => STATUTS[statut].ton;

export const libelleEcheance = (echeance: Pick<Echeance, 'type' | 'numero'>): string =>
  echeance.type === 'FraisInscription'
    ? 'Frais d’inscription'
    : echeance.type === 'PrixNiveau'
      ? 'Prix du niveau'
      : `Mensualité ${echeance.numero}`;

export const nomComplet = (personne: { prenom: string; nom: string }): string => `${personne.prenom} ${personne.nom}`;

const ROLES: Record<Role, string> = { Directeur: 'Directeur', Secretaire: 'Secrétaire', Enseignant: 'Enseignant' };

/** Le poste d'un membre du personnel, avec ses accents. */
export const libelleRole = (role: Role): string => ROLES[role];
