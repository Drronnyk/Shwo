import { PositionSite } from '../../core/modeles';

/** Où la carte s'ouvre : un centre et un niveau de zoom (6 = un pays, 13 = une ville, 18 = un bâtiment). */
export interface VueCarte extends PositionSite {
  zoom: number;
}

const CAMEROUN: VueCarte = { latitude: 5.7, longitude: 12.4, zoom: 6 };

/** Le centre approximatif des grandes villes : de quoi ouvrir la carte au bon endroit, jamais une position de site. */
const VILLES: Record<string, [latitude: number, longitude: number]> = {
  douala: [4.051, 9.768],
  yaounde: [3.848, 11.502],
  bafoussam: [5.478, 10.418],
  bamenda: [5.963, 10.159],
  garoua: [9.301, 13.398],
  maroua: [10.596, 14.325],
  ngaoundere: [7.328, 13.585],
  bertoua: [4.577, 13.685],
  ebolowa: [2.9, 11.15],
  buea: [4.153, 9.241],
  limbe: [4.023, 9.195],
  kribi: [2.941, 9.91],
};

/** La carte d'un site pas encore placé : sa ville si on la connaît, sinon tout le Cameroun. */
export function vueDeDepart(ville: string): VueCarte {
  const cle = ville.trim().toLowerCase().normalize('NFD').replace(/\p{Diacritic}/gu, '');
  const connue = Object.hasOwn(VILLES, cle) ? VILLES[cle] : null;
  return connue ? { latitude: connue[0], longitude: connue[1], zoom: 13 } : CAMEROUN;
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

/**
 * Les liens officiels vers Google Maps (« Maps URLs »), gratuits et sans clé.
 * https://developers.google.com/maps/documentation/urls/get-started
 */
export function liensGoogleMaps(position: PositionSite): { lieu: string; itineraire: string; satellite: string } {
  const point = encodeURIComponent(`${position.latitude},${position.longitude}`);
  return {
    lieu: `https://www.google.com/maps/search/?api=1&query=${point}`,
    itineraire: `https://www.google.com/maps/dir/?api=1&destination=${point}`,
    satellite: `https://www.google.com/maps/@?api=1&map_action=map&center=${point}&zoom=19&basemap=satellite`,
  };
}
