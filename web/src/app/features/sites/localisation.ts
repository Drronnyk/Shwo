import { PositionSite, Site } from '../../core/modeles';
import { Ville } from '../../core/villes';
import { PAYS } from '../../shared/format/indicatifs';
import { simplifier } from '../../shared/format/recherche';

/** Où la carte s'ouvre : un centre et un niveau de zoom (6 = un pays, 13 = une ville, 18 = un bâtiment). */
export interface VueCarte extends PositionSite {
  zoom: number;
}

/** Le pays et la ville d'un site. */
export interface Lieu {
  /** Code ISO à deux lettres : « CM ». */
  pays: string;
  ville: string;
  /** Le centre de la ville choisie dans la liste : il départage deux villes du même nom. */
  centre?: PositionSite;
}

/** Le pays d'un site quand rien n'est précisé, comme dans l'API. */
export const PAYS_PAR_DEFAUT = 'CM';

export const lieuDuSite = (site: Site): Lieu => ({ pays: site.pays ?? PAYS_PAR_DEFAUT, ville: site.ville });

export const nomDuPays = (iso: string): string => PAYS.find((p) => p.iso === iso)?.nom ?? iso;

/** « Douala », ou « Dakar, Sénégal » : le pays n'apprend rien quand c'est celui de tous les jours. */
export function nomDuLieu(site: Site): string {
  const { pays, ville } = lieuDuSite(site);
  return pays === PAYS_PAR_DEFAUT ? ville : `${ville}, ${nomDuPays(pays)}`;
}

const LE_MONDE: VueCarte = { latitude: 10, longitude: 10, zoom: 2 };

/** La carte s'ouvre sur la ville si on sait où elle est, sinon sur tout le pays. */
export function vueDuLieu({ ville, centre }: Lieu, villes: readonly Ville[]): VueCarte {
  const cle = simplifier(ville.trim());
  const connue = centre ?? villes.find((v) => simplifier(v.nom) === cle);
  return connue ? { latitude: connue.latitude, longitude: connue.longitude, zoom: 13 } : vueDuPays(villes);
}

/** Le milieu des villes du pays, et un zoom selon leur étendue. La médiane ignore les îles lointaines. */
function vueDuPays(villes: readonly Ville[]): VueCarte {
  if (villes.length === 0) {
    return LE_MONDE;
  }
  const trier = (degres: number[]): number[] => degres.sort((a, b) => a - b);
  const latitudes = trier(villes.map((v) => v.latitude));
  const longitudes = trier(villes.map((v) => v.longitude));
  const part = (degres: number[], p: number): number => degres[Math.round((degres.length - 1) * p)];
  const etendue = (degres: number[]): number => part(degres, 0.98) - part(degres, 0.02);
  const largeur = Math.max(etendue(latitudes), etendue(longitudes), 0.1);
  return {
    latitude: part(latitudes, 0.5),
    longitude: part(longitudes, 0.5),
    zoom: Math.min(12, Math.max(3, Math.round(Math.log2(360 / largeur)) + 1)),
  };
}

const arrondir = (degres: number): number => Math.round(degres * 1e6) / 1e6;

/** Six décimales, comme en base ; null si le point sort du globe. */
export function versPosition(latitude: number, longitude: number): PositionSite | null {
  const possible = Math.abs(latitude) <= 90 && Math.abs(longitude) <= 180;
  return possible ? { latitude: arrondir(latitude), longitude: arrondir(longitude) } : null;
}

/** « 4.0511, 9.7021 » : la forme que Google Maps affiche et comprend. */
export function enCoordonnees(position: PositionSite): string {
  return `${position.latitude}, ${position.longitude}`;
}

const NOMBRE = String.raw`(-?\d{1,3}(?:\.\d+)?)`;
/** Du plus précis au moins précis : le lieu épinglé, le point cherché, puis le simple centre de la carte. */
const FORMES_DE_LIEN = [
  new RegExp(`!3d${NOMBRE}!4d${NOMBRE}`),
  new RegExp(`[?&](?:q|query|ll|destination)=(?:loc:)?${NOMBRE},\\s*${NOMBRE}`),
  new RegExp(`/(?:search|place|dir/[^/]*)/${NOMBRE},\\s*${NOMBRE}`),
  new RegExp(`@${NOMBRE},${NOMBRE}`),
];

/**
 * Lit ce qu'on colle : « 4.0511, 9.7021 » (clic droit dans Google Maps), « 4,0511 9,7021 » à la française,
 * ou le lien complet d'un lieu Google Maps. Null si on n'y trouve pas de point possible.
 */
export function lirePosition(saisie: string): PositionSite | null {
  const texte = saisie.trim();
  let trouve: RegExpExecArray | null = null;
  if (/^https?:\/\//i.test(texte)) {
    const lien = decoder(texte);
    for (const forme of FORMES_DE_LIEN) {
      trouve ??= forme.exec(lien);
    }
  } else {
    trouve =
      new RegExp(`^${NOMBRE}\\s*[,;\\s]\\s*${NOMBRE}$`).exec(texte) ??
      /^(-?\d{1,3},\d+)\s*[;\s]\s*(-?\d{1,3},\d+)$/.exec(texte);
  }
  if (!trouve) {
    return null;
  }
  const [latitude, longitude] = [trouve[1], trouve[2]].map((n) => Number(n.replace(',', '.')));
  return versPosition(latitude, longitude);
}

function decoder(lien: string): string {
  try {
    // Dans une adresse, « + » vaut une espace.
    return decodeURIComponent(lien.replaceAll('+', ' '));
  } catch {
    return lien;
  }
}

/** Un lien « Partager » de Google Maps : il ne contient pas la position, seul Google sait où il mène. */
export function estLienCourt(saisie: string): boolean {
  return /^https?:\/\/(maps\.app\.goo\.gl|goo\.gl)\//i.test(saisie.trim());
}
