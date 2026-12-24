import type { IconNode } from 'lucide';
import { BadgeCheck, BellRing, Building2, CalendarOff, Clock, GraduationCap, History, Image, Landmark, ReceiptText, Scale, ShieldCheck, UserCog, Wallet } from 'lucide';

/**
 * Une entrée du panneau de gauche des Paramètres : un titre, une phrase qui dit ce qu'on y règle,
 * et l'adresse où elle mène. Les sections propres aux Paramètres s'ouvrent à droite (« /parametres/centre ») ;
 * les écrans qui existent déjà ailleurs (Sites, Personnel) y sont seulement rangés, le lien y renvoie.
 */
export interface SectionParametres {
  titre: string;
  sousTitre: string;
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
      { titre: 'Identité du centre', sousTitre: 'Nom et coordonnées', icone: Landmark, lien: '/parametres/centre' },
      { titre: 'Logo', sousTitre: 'Image en tête des reçus', icone: Image, lien: '/parametres/logo' },
      { titre: 'Mentions légales', sousTitre: 'Agrément et contribuable', icone: Scale, lien: '/parametres/mentions-legales' },
      { titre: 'Utilisateurs et accès', sousTitre: 'Comptes et rôles', icone: ShieldCheck, lien: '/parametres/utilisateurs' },
      { titre: 'Abonnement et factures', sousTitre: 'Forfait Shwo et échéance', icone: BadgeCheck, lien: '/parametres/abonnement' },
      { titre: 'Journal d’activité', sousTitre: 'Qui a fait quoi, et quand', icone: History, lien: '/parametres/journal' },
      { titre: 'Sites', sousTitre: 'Lieux, horaires et langues', icone: Building2, lien: '/sites', ailleurs: true },
      { titre: 'Personnel', sousTitre: 'Les fiches de l’équipe', icone: UserCog, lien: '/personnel', ailleurs: true },
    ],
  },
  {
    titre: 'Enseignement',
    sections: [
      { titre: 'Langues et niveaux', sousTitre: 'Durée, contenu et prix', icone: GraduationCap, lien: '/parametres/niveaux' },
      { titre: 'Calendrier', sousTitre: 'Jours fériés et fermetures', icone: CalendarOff, lien: '/parametres/calendrier' },
    ],
  },
  {
    titre: 'Guichet',
    sections: [
      { titre: 'Créneaux', sousTitre: 'Plages horaires des sessions', icone: Clock, lien: '/parametres/creneaux' },
      { titre: 'Paiements', sousTitre: 'Moyens acceptés', icone: Wallet, lien: '/parametres/paiements' },
      { titre: 'Reçus', sousTitre: 'Style, mentions et aperçu', icone: ReceiptText, lien: '/parametres/recus' },
      { titre: 'Relances', sousTitre: 'E-mail aux impayés', icone: BellRing, lien: '/parametres/relances' },
    ],
  },
];
