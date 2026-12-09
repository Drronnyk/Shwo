import type { IconNode } from 'lucide';
import {
  Building2, ChartColumnBig, HandCoins, House, Languages, UserRoundPlus, UsersRound, UserCog,
} from 'lucide';
import { Role } from '../core/modeles';

export interface EntreeMenu {
  libelle: string;
  icone: IconNode;
  /** Null : l'écran n'est pas encore construit. L'entrée s'affiche, marquée « bientôt », sans lien. */
  lien: string | null;
  /** Le lien est actif seulement sur cette adresse exacte (l'accueil, sinon il serait toujours actif). */
  exact?: boolean;
  roles: readonly Role[];
}

export interface SectionMenu {
  titre: string;
  entrees: EntreeMenu[];
}

const TOUS: readonly Role[] = ['Directeur', 'Secretaire', 'Enseignant'];
const SECRETARIAT: readonly Role[] = ['Directeur', 'Secretaire'];
const DIRECTION: readonly Role[] = ['Directeur'];

/**
 * Le menu de Shwo, décrit comme une donnée : un seul endroit à modifier quand un écran arrive,
 * et une règle testable pour savoir qui voit quoi. L'API reste la vraie protection.
 */
const MENU: SectionMenu[] = [
  {
    titre: 'Pilotage',
    entrees: [
      { libelle: 'Accueil', icone: House, lien: '/', exact: true, roles: TOUS },
      { libelle: 'Tableau de bord', icone: ChartColumnBig, lien: null, roles: DIRECTION },
    ],
  },
  {
    titre: 'Guichet',
    entrees: [
      { libelle: 'Apprenants', icone: UsersRound, lien: '/apprenants', exact: true, roles: TOUS },
      { libelle: 'Nouvel apprenant', icone: UserRoundPlus, lien: '/apprenants/nouveau', roles: SECRETARIAT },
      { libelle: 'Impayés', icone: HandCoins, lien: '/impayes', roles: SECRETARIAT },
    ],
  },
  {
    titre: 'Référentiel',
    entrees: [
      { libelle: 'Sites', icone: Building2, lien: null, roles: DIRECTION },
      { libelle: 'Langues et tarifs', icone: Languages, lien: null, roles: DIRECTION },
    ],
  },
  {
    titre: 'Administration',
    entrees: [{ libelle: 'Personnel', icone: UserCog, lien: null, roles: DIRECTION }],
  },
];

/** Les sections que ce rôle voit, sans les entrées qui lui sont fermées ni les sections devenues vides. */
export function navigationPour(role: Role): SectionMenu[] {
  return MENU.map((section) => ({
    titre: section.titre,
    entrees: section.entrees.filter((entree) => entree.roles.includes(role)),
  })).filter((section) => section.entrees.length > 0);
}
