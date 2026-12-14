import type { IconNode } from 'lucide';
import {
  Building2, ClipboardList, HandCoins, House, Languages, LayoutDashboard, Settings, UserCog, UsersRound, Wallet,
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
 * Les dix onglets de Shwo, décrits comme une donnée : un seul endroit à modifier quand un écran arrive,
 * et une règle testable pour savoir qui voit quoi. L'API reste la vraie protection.
 * Les nouveaux onglets sont réservés au directeur, en attendant de décider ce que voient
 * la secrétaire et l'enseignant.
 */
const MENU: SectionMenu[] = [
  {
    titre: 'Pilotage',
    entrees: [
      { libelle: 'Accueil', icone: House, lien: '/', exact: true, roles: TOUS },
      // Les chiffres du site, d'un coup d'œil : la secrétaire voit le sien, le directeur celui qu'il choisit.
      { libelle: 'Tableau de bord', icone: LayoutDashboard, lien: '/tableau-de-bord', roles: SECRETARIAT },
    ],
  },
  {
    titre: 'Guichet',
    entrees: [
      { libelle: 'Apprenants', icone: UsersRound, lien: '/apprenants', roles: TOUS },
      // Tous les dossiers du site : langue, niveau, statut.
      { libelle: 'Inscriptions', icone: ClipboardList, lien: '/inscriptions', roles: SECRETARIAT },
      // Le journal de caisse : ce qui est entré, par qui, par quel moyen.
      { libelle: 'Encaissements', icone: Wallet, lien: '/encaissements', roles: SECRETARIAT },
      // Ce qui reste à recevoir : la main tendue vers les pièces.
      { libelle: 'Impayés', icone: HandCoins, lien: '/impayes', roles: SECRETARIAT },
    ],
  },
  {
    titre: 'Référentiel',
    entrees: [
      { libelle: 'Sites', icone: Building2, lien: null, roles: DIRECTION },
      // Les langues, leurs niveaux et leurs prix. La secrétaire les consulte pour son site.
      { libelle: 'Langues', icone: Languages, lien: '/langues', roles: SECRETARIAT },
    ],
  },
  {
    titre: 'Administration',
    entrees: [
      { libelle: 'Personnel', icone: UserCog, lien: '/personnel', roles: DIRECTION },
      // Le centre : nom et logo des reçus, délai avant un retard de paiement…
      { libelle: 'Paramètres', icone: Settings, lien: null, roles: DIRECTION },
    ],
  },
];

/** Les sections que ce rôle voit, sans les entrées qui lui sont fermées ni les sections devenues vides. */
export function navigationPour(role: Role): SectionMenu[] {
  return MENU.map((section) => ({
    titre: section.titre,
    entrees: section.entrees.filter((entree) => entree.roles.includes(role)),
  })).filter((section) => section.entrees.length > 0);
}
