import type { Echeance, Filiation, MentionsLegales, ModePaiement, Objectif, Role, StatutInscription, TypeContrat } from '../../core/modeles';
import type { TonPastille } from '../ui/pastille';
import type { Choix } from './etat-civil';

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
  Annulee: { libelle: 'Annulée', ton: 'neutre' },
};

/** Pourquoi l'apprenant suit des cours. */
export const OBJECTIFS: readonly Choix<Objectif>[] = [
  { valeur: 'Visa', libelle: 'Visa' },
  { valeur: 'Etudes', libelle: 'Études' },
  { valeur: 'Travail', libelle: 'Travail' },
  { valeur: 'RegroupementFamilial', libelle: 'Regroupement familial' },
  { valeur: 'Examen', libelle: 'Examen' },
];

export const FILIATIONS: readonly Choix<Filiation>[] = [
  { valeur: 'Pere', libelle: 'Père' },
  { valeur: 'Mere', libelle: 'Mère' },
  { valeur: 'Tuteur', libelle: 'Tuteur ou tutrice' },
  { valeur: 'GrandParent', libelle: 'Grand-parent' },
  { valeur: 'OncleOuTante', libelle: 'Oncle ou tante' },
  { valeur: 'FrereOuSoeur', libelle: 'Frère ou sœur' },
  { valeur: 'Conjoint', libelle: 'Conjoint ou conjointe' },
  { valeur: 'Autre', libelle: 'Autre' },
];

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

/** Un dossier actif dont la date de fin est passée n'est plus « Active » à l'écran : il attend la suite. */
export const libelleStatut = (statut: StatutInscription, niveauFini = false): string =>
  niveauFini ? 'Niveau fini' : STATUTS[statut].libelle;

export const tonStatut = (statut: StatutInscription, niveauFini = false): TonPastille =>
  niveauFini ? 'attente' : STATUTS[statut].ton;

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

const CONTRATS: Record<TypeContrat, string> = { Cdi: 'CDI', Cdd: 'CDD', Vacataire: 'Vacataire', Stagiaire: 'Stagiaire' };

export const TYPES_CONTRAT = Object.keys(CONTRATS) as TypeContrat[];

export const libelleContrat = (type: TypeContrat): string => CONTRATS[type];
