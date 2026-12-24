import type { IconNode } from 'lucide';
import { List, LockKeyhole, Users } from 'lucide';

/** Les textes et les images de la page d'accueil publique, à part des composants : on les relit et on les change ici. */

const IMAGES = '/images/vitrine/';

/** Une bulle du défilé : quelqu'un salue dans la langue qu'il apprend. Le drapeau est celui de la langue, pas de la personne. */
export interface Salut {
  image: string;
  /** Un dessin est détouré : il se pose sur une couleur. Une photo remplit la bulle. */
  dessin?: true;
  mot: string;
  /** Le code BCP 47 du mot, pour que les lecteurs d'écran le prononcent bien. */
  langue: string;
  /** Le fichier du drapeau : drapeaux/de.svg. */
  drapeau: string;
}

/** Photos et dessins alternent. Sources et licences : docs/photos.md. */
export const SALUTS: Salut[] = [
  { image: `${IMAGES}amphi-boucles.webp`, mot: 'Hallo', langue: 'de', drapeau: 'de' },
  { image: `${IMAGES}dessin-kofi.webp`, dessin: true, mot: '你好', langue: 'zh', drapeau: 'cn' },
  { image: `${IMAGES}costume.webp`, mot: 'Hello', langue: 'en', drapeau: 'gb' },
  { image: `${IMAGES}dessin-mei.webp`, dessin: true, mot: 'Bonjour', langue: 'fr', drapeau: 'fr' },
  { image: `${IMAGES}corail.webp`, mot: '¡Hola!', langue: 'es', drapeau: 'es' },
  { image: `${IMAGES}dessin-youssef.webp`, dessin: true, mot: 'Habari', langue: 'sw', drapeau: 'tz' },
  { image: `${IMAGES}amphi-brune.webp`, mot: 'Ciao', langue: 'it', drapeau: 'it' },
  { image: `${IMAGES}dessin-amina.webp`, dessin: true, mot: '안녕', langue: 'ko', drapeau: 'kr' },
  { image: `${IMAGES}profil.webp`, mot: 'Olá', langue: 'pt', drapeau: 'pt' },
  { image: `${IMAGES}dessin-rose.webp`, dessin: true, mot: 'こんにちは', langue: 'ja', drapeau: 'jp' },
  { image: `${IMAGES}chemise-blanche.webp`, mot: 'Merhaba', langue: 'tr', drapeau: 'tr' },
  { image: `${IMAGES}dessin-giulia.webp`, dessin: true, mot: 'مرحبا', langue: 'ar', drapeau: 'arab' },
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

/** Tout ce que fait Shwo, par famille. */
export const FAMILLES: { titre: string; fonctions: string[] }[] = [
  {
    titre: 'Accueil et inscriptions',
    fonctions: [
      'Fiches des apprenants avec photo', 'Inscription en un parcours', 'Espace apprenant en ligne', 'Import de vos fichiers',
    ],
  },
  {
    titre: 'Enseignement',
    fonctions: [
      'Langues et niveaux de A1 à C2', 'Sessions et créneaux', 'Emplois du temps et salles', 'Présences',
      'Progression et bulletins', 'Préparation aux examens',
    ],
  },
  {
    titre: 'Argent',
    fonctions: [
      'Tarifs par site et par niveau', 'Orange Money, MTN Mobile Money', 'Espèces et virement', 'Reçus PDF à votre logo',
      'Impayés et relances automatiques', 'Vente de manuels et stock',
    ],
  },
  {
    titre: 'Pilotage',
    fonctions: [
      'Tous vos sites sur une carte', 'Tableau de bord', 'Équipe et droits d’accès', 'Jours fériés et fermetures',
      'Journal d’activité', 'Application mobile, français et anglais',
    ],
  },
];

export const ETAPES = [
  { titre: 'On en parle', detail: 'Une démo avec vos sites, vos langues et vos tarifs.' },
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
    question: 'Puis-je gérer plusieurs sites\u00a0?',
    reponse:
      'Oui. Chaque site a ses coordonnées, ses horaires, ses langues et son équipe. La direction passe de l’un à l’autre ou les affiche tous ensemble.',
  },
  {
    question: 'Quelles langues puis-je enseigner\u00a0?',
    reponse: 'Celles que vous voulez. Vous créez vos langues, vos niveaux de A1 à C2 et vos prix, site par site.',
  },
  {
    question: 'Comment mes apprenants paient-ils\u00a0?',
    reponse:
      'Par Orange Money, MTN Mobile Money, espèces ou virement. Le reçu porte votre logo et votre propre numérotation.',
  },
  {
    question: 'Puis-je reprendre mes fichiers actuels\u00a0?',
    reponse: 'Oui. Nous importons vos données au démarrage. Ce service se paie une seule fois.',
  },
  {
    question: 'Les relances partent-elles toutes seules\u00a0?',
    reponse:
      'Oui, par SMS, WhatsApp ou e-mail, avec votre texte et aux dates que vous choisissez. Vous pouvez aussi relancer à la main.',
  },
];
