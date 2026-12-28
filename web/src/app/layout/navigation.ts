import type { IconNode } from 'lucide';
import {
  Award, BookOpen, Building2, CalendarDays, ClipboardList, Globe, HandCoins, House, Languages, LayoutDashboard, LayoutGrid, ReceiptText, Settings, Tag, UserCog, UsersRound, Wallet,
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
  /** Réservée à l'administrateur de la plateforme, quel que soit son rôle dans son centre. */
  plateforme?: true;
}

export interface SectionMenu {
  titre: string;
  entrees: EntreeMenu[];
}

const TOUS: readonly Role[] = ['Directeur', 'Secretaire', 'Enseignant'];
const SECRETARIAT: readonly Role[] = ['Directeur', 'Secretaire'];
const DIRECTION: readonly Role[] = ['Directeur'];

/**
 * Les onglets de Shwo, décrits comme une donnée : un seul endroit à modifier quand un écran arrive,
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
      // Les cours et les préparations d'examen du site : dates, places, créneau, inscrits.
      { libelle: 'Sessions', icone: CalendarDays, lien: '/sessions', roles: SECRETARIAT },
      // Le journal de caisse : ce qui est entré, par qui, par quel moyen.
      { libelle: 'Encaissements', icone: Wallet, lien: '/encaissements', roles: SECRETARIAT },
      // Ce qui reste à recevoir : la main tendue vers les pièces.
      { libelle: 'Impayés', icone: HandCoins, lien: '/impayes', roles: SECRETARIAT },
      // Les manuels vendus au guichet : le catalogue (directeur) et le stock du site.
      { libelle: 'Documents', icone: BookOpen, lien: '/documents', roles: SECRETARIAT },
    ],
  },
  {
    titre: 'Référentiel',
    entrees: [
      { libelle: 'Sites', icone: Building2, lien: '/sites', roles: DIRECTION },
      // Les langues, leurs niveaux et leurs prix. La secrétaire les consulte pour son site.
      { libelle: 'Langues', icone: Languages, lien: '/langues', roles: SECRETARIAT },
      // Le catalogue des examens préparés, tenu par le directeur ; la secrétaire y ouvre des préparations.
      { libelle: 'Certifications et examens', icone: Award, lien: '/examens', roles: SECRETARIAT },
    ],
  },
  {
    titre: 'Administration',
    entrees: [
      { libelle: 'Personnel', icone: UserCog, lien: '/personnel', roles: DIRECTION },
    ],
  },
  {
    titre: 'Plateforme',
    entrees: [
      // Les centres de langues clients de Shwo : les ouvrir, les suspendre.
      { libelle: 'Centres', icone: Globe, lien: '/plateforme/centres', roles: TOUS, plateforme: true },
      // Les abonnements facturés à chaque centre, et leur paiement.
      { libelle: 'Factures', icone: ReceiptText, lien: '/plateforme/factures', roles: TOUS, plateforme: true },
      // Les abonnements à Shwo affichés sur la page d'accueil publique : prix, limites, ordre.
      { libelle: 'Forfaits et tarifs', icone: Tag, lien: '/plateforme/forfaits', roles: TOUS, plateforme: true },
      // La galerie des composants : un outil de fabrication, sans intérêt pour un centre.
      { libelle: 'Atelier des composants', icone: LayoutGrid, lien: '/atelier', roles: TOUS, plateforme: true },
    ],
  },
];

/**
 * Le pied du menu, toujours à l'écran pendant que les sections défilent. Les réglages du centre (identité, logo,
 * créneaux, reçus…) y sont : tout en bas de la liste, un petit écran les cachait.
 */
const PIED: EntreeMenu[] = [{ libelle: 'Paramètres', icone: Settings, lien: '/parametres', roles: DIRECTION }];

/** Les entrées du pied du menu pour ce rôle. Vide : le pied ne s'affiche pas. */
export function piedPour(role: Role): EntreeMenu[] {
  return PIED.filter((entree) => entree.roles.includes(role));
}

/**
 * Les sections que ce rôle voit, sans les entrées qui lui sont fermées ni les sections devenues vides.
 * La section Plateforme s'ajoute pour l'administrateur de la plateforme.
 */
export function navigationPour(role: Role, administrateurPlateforme = false): SectionMenu[] {
  return MENU.map((section) => ({
    titre: section.titre,
    entrees: section.entrees.filter(
      (entree) => entree.roles.includes(role) && (!entree.plateforme || administrateurPlateforme),
    ),
  })).filter((section) => section.entrees.length > 0);
}
