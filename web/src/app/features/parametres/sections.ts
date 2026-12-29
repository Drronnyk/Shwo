import type { IconNode } from 'lucide';
import { BadgeCheck, BellRing, Building2, CalendarOff, Clock, GraduationCap, History, Image, Landmark, ReceiptText, Scale, ShieldCheck, UserCog, Wallet } from 'lucide';

/**
 * Une entrée du panneau de gauche des Paramètres : un titre et l'adresse où il mène. Les sections propres
 * aux Paramètres s'ouvrent à droite (« /parametres/centre ») ; les écrans qui existent déjà ailleurs
 * (Sites, Personnel, Langues) y sont seulement rangés, le lien y renvoie.
 */
export interface SectionParametres {
  titre: string;
  icone: IconNode;
  lien: string;
  /** Vrai : l'entrée ouvre un autre écran de Shwo au lieu d'un panneau des Paramètres. */
  ailleurs?: true;
}

export interface GroupeParametres {
  titre: string;
  sections: SectionParametres[];
}

/**
 * Tous les réglages, décrits comme une donnée, comme le menu principal : un nouveau réglage, c'est une
 * entrée ici et une route enfant dans app.routes.ts. Les groupes gardent la liste lisible quand elle s'allonge.
 */
export const GROUPES_PARAMETRES: GroupeParametres[] = [
  {
    titre: 'Organisation',
    sections: [
      { titre: 'Identité du centre', icone: Landmark, lien: '/parametres/centre' },
      { titre: 'Logo', icone: Image, lien: '/parametres/logo' },
      { titre: 'Mentions légales', icone: Scale, lien: '/parametres/mentions-legales' },
      { titre: 'Utilisateurs et accès', icone: ShieldCheck, lien: '/parametres/utilisateurs' },
      { titre: 'Abonnement et factures', icone: BadgeCheck, lien: '/parametres/abonnement' },
      { titre: 'Journal d’activité', icone: History, lien: '/parametres/journal' },
      { titre: 'Sites', icone: Building2, lien: '/sites', ailleurs: true },
      { titre: 'Personnel', icone: UserCog, lien: '/personnel', ailleurs: true },
    ],
  },
  {
    titre: 'Enseignement',
    sections: [
      { titre: 'Langues, niveaux et prix', icone: GraduationCap, lien: '/langues', ailleurs: true },
      { titre: 'Calendrier', icone: CalendarOff, lien: '/parametres/calendrier' },
    ],
  },
  {
    titre: 'Guichet',
    sections: [
      { titre: 'Créneaux', icone: Clock, lien: '/parametres/creneaux' },
      { titre: 'Paiements', icone: Wallet, lien: '/parametres/paiements' },
      { titre: 'Reçus', icone: ReceiptText, lien: '/parametres/recus' },
      { titre: 'Relances', icone: BellRing, lien: '/parametres/relances' },
    ],
  },
];
