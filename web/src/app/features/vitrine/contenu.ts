import type { IconNode } from 'lucide';
import { ChartColumn, GraduationCap, List, LockKeyhole, UserPlus, Users, Wallet } from 'lucide';

/** Les textes et les images de la page d'accueil publique, à part des composants : on les relit et on les change ici. */

const IMAGES = '/images/vitrine/';

/** Une bulle du défilé : quelqu'un salue dans la langue qu'il apprend. Le drapeau est celui de la langue, pas de la personne. */
export interface Salut {
  image: string;
  mot: string;
  /** Le code BCP 47 du mot, pour que les lecteurs d'écran le prononcent bien. */
  langue: string;
  /** Le fichier du drapeau : drapeaux/de.svg. */
  drapeau: string;
}

/** De vraies personnes, sans nom ni témoignage : elles illustrent, elles ne recommandent pas Shwo (docs/photos.md). */
export const SALUTS: Salut[] = [
  { image: `${IMAGES}casque.webp`, mot: 'Hallo', langue: 'de', drapeau: 'de' },
  { image: `${IMAGES}sac-a-dos.webp`, mot: 'Hello', langue: 'en', drapeau: 'gb' },
  { image: `${IMAGES}foulard.webp`, mot: 'Bonjour', langue: 'fr', drapeau: 'fr' },
  { image: `${IMAGES}locks.webp`, mot: '你好', langue: 'zh', drapeau: 'cn' },
  { image: `${IMAGES}sac-jaune.webp`, mot: '¡Hola!', langue: 'es', drapeau: 'es' },
  { image: `${IMAGES}chemise-bleue.webp`, mot: 'Ciao', langue: 'it', drapeau: 'it' },
  { image: `${IMAGES}rousse.webp`, mot: 'Habari', langue: 'sw', drapeau: 'tz' },
  { image: `${IMAGES}capuche.webp`, mot: '안녕', langue: 'ko', drapeau: 'kr' },
  { image: `${IMAGES}sac-rouge.webp`, mot: 'Olá', langue: 'pt', drapeau: 'pt' },
  { image: `${IMAGES}parc.webp`, mot: 'مرحبا', langue: 'ar', drapeau: 'arab' },
  { image: `${IMAGES}turban.webp`, mot: 'こんにちは', langue: 'ja', drapeau: 'jp' },
  { image: `${IMAGES}cahiers.webp`, mot: 'Merhaba', langue: 'tr', drapeau: 'tr' },
];

/** « Shwo veut dire… » : le même mot, dans les langues qui défilent. */
export const LANGUE_EN_TOUTES_LANGUES = [
  { mot: 'langue', langue: 'fr', drapeau: 'fr' },
  { mot: 'language', langue: 'en', drapeau: 'gb' },
  { mot: 'Sprache', langue: 'de', drapeau: 'de' },
  { mot: 'lengua', langue: 'es', drapeau: 'es' },
  { mot: 'lingua', langue: 'it', drapeau: 'it' },
  { mot: 'lugha', langue: 'sw', drapeau: 'tz' },
  { mot: 'língua', langue: 'pt', drapeau: 'pt' },
  { mot: 'dil', langue: 'tr', drapeau: 'tr' },
];

export interface Famille {
  /** L'ancre de la famille dans la page : le menu du haut y mène. */
  ancre: string;
  icone: IconNode;
  titre: string;
  /** Une ligne pour le menu du haut. */
  resume: string;
  fonctions: string[];
}

/** Tout ce que fait Shwo, par famille : le menu du haut et la liste complète lisent la même source. */
export const FAMILLES: Famille[] = [
  {
    ancre: 'accueil-inscriptions', icone: UserPlus, titre: 'Accueil et inscriptions', resume: 'Du premier contact au premier cours',
    fonctions: [
      'Fiches des apprenants avec photo', 'Inscription en un parcours', 'Espace apprenant en ligne', 'Import de vos fichiers',
    ],
  },
  {
    ancre: 'enseignement', icone: GraduationCap, titre: 'Enseignement', resume: 'Cours, présences et progression',
    fonctions: [
      'Langues et niveaux de A1 à C2', 'Sessions et créneaux', 'Emplois du temps et salles', 'Présences',
      'Progression et bulletins', 'Préparation aux examens',
    ],
  },
  {
    ancre: 'finances', icone: Wallet, titre: 'Finances', resume: 'Paiements, reçus et relances',
    fonctions: [
      'Tarifs par niveau', 'Orange Money, MTN Mobile Money', 'Espèces et virement', 'Reçus PDF à votre logo',
      'Impayés et relances automatiques', 'Vente de manuels et stock',
    ],
  },
  {
    ancre: 'pilotage', icone: ChartColumn, titre: 'Pilotage', resume: 'Toute l’activité en un coup d’œil',
    fonctions: [
      'Tableau de bord', 'Équipe et droits d’accès', 'Jours fériés et fermetures', 'Journal d’activité',
      'Un ou plusieurs sites', 'Application mobile, français et anglais',
    ],
  },
];

export const ETAPES = [
  { titre: 'On en parle', detail: 'Une démo avec vos langues, vos niveaux et vos tarifs.' },
  { titre: 'On installe', detail: 'Vos fichiers sont importés, votre logo est posé, vos niveaux sont prêts.' },
  { titre: 'On démarre', detail: 'L’équipe reçoit ses accès par e-mail. Les inscriptions commencent.' },
];

export const GARANTIES: { icone: IconNode; titre: string; detail: string }[] = [
  {
    icone: LockKeyhole, titre: 'Un espace par centre',
    detail: 'Aucun centre ne voit les apprenants, les paiements ou les réglages d’un autre.',
  },
  { icone: Users, titre: 'Des droits par métier', detail: 'Chacun n’ouvre que ce qui le concerne.' },
  { icone: List, titre: 'Un journal d’activité', detail: 'Qui a encaissé, annulé, modifié, et quand : tout est écrit.' },
];

export const QUESTIONS = [
  {
    question: 'Shwo convient-il à un centre avec un seul site\u00a0?',
    reponse:
      'Oui. Inscriptions, cours, finances et relances\u00a0: tout est là dès le premier site. Si vous en ouvrez un autre, il rejoint le même espace, avec son équipe et ses tarifs.',
  },
  {
    question: 'Quelles langues puis-je enseigner\u00a0?',
    reponse: 'Celles que vous voulez. Vous créez vos langues, vos niveaux de A1 à C2 et vos tarifs.',
  },
  {
    question: 'Comment mes apprenants paient\u2011ils\u00a0?',
    reponse:
      'Par Orange Money, MTN Mobile Money, espèces ou virement. Le reçu porte votre logo et votre propre numérotation.',
  },
  {
    question: 'Puis-je reprendre mes fichiers actuels\u00a0?',
    reponse:
      'Oui. Notre équipe importe vos données au démarrage, et vous retrouvez vos apprenants dès le premier jour. Cet accompagnement est proposé en option.',
  },
  {
    question: 'Les relances partent-elles toutes seules\u00a0?',
    reponse:
      'Oui, par SMS, WhatsApp ou e-mail, avec votre texte et aux dates que vous choisissez. Vous pouvez aussi relancer à la main.',
  },
];
