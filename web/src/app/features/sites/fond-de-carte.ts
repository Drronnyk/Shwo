import { PositionSite } from '../../core/modeles';
import { VueCarte } from './localisation';

/**
 * Ce que Shwo attend d'une carte, quel que soit son fournisseur : montrer un repère, dire où l'on clique.
 * Google Maps et OpenStreetMap ont chacun leur version (fond-google.ts, fond-openstreetmap.ts).
 */
export interface FondDeCarte {
  /** Place le repère ; `recentrer` y amène aussi la vue. Null : pas de repère. */
  montrer(position: PositionSite | null, recentrer: boolean): void;
  /** Amène la vue ailleurs, sans toucher au repère. */
  aller(vue: VueCarte): void;
  detruire(): void;
}

export interface OptionsFond {
  /** Un élément vide, à remplir. */
  cadre: HTMLElement;
  depart: VueCarte;
  /** Un clic sur la carte, ou le repère relâché après un glissement. */
  choisir: (latitude: number, longitude: number) => void;
}

/** Assez près pour distinguer les bâtiments. */
export const ZOOM_SITE = 17;

export const TAILLE_REPERE = { largeur: 32, hauteur: 42 };

/** Le repère de Shwo, dont la pointe touche le bas de l'image. */
export function dessinerRepere(couleur: string): string {
  const { largeur, hauteur } = TAILLE_REPERE;
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${largeur} ${hauteur}" width="${largeur}" height="${hauteur}" aria-hidden="true">
    <path fill="${couleur}" stroke="white" stroke-width="2" d="M16 1C7.7 1 1 7.7 1 16c0 11 15 25 15 25s15-14 15-25C31 7.7 24.3 1 16 1Z" />
    <circle fill="white" cx="16" cy="16" r="5.5" />
  </svg>`;
}
