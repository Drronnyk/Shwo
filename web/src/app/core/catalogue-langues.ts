/**
 * Les langues que le directeur ajoute d'un clic : le drapeau, le nom et le code vont ensemble,
 * pour qu'un drapeau anglais ne porte jamais le nom « Allemand ».
 * Une langue absente de la liste se crée avec « Autre langue » : on tape son nom et on choisit son drapeau
 * parmi les pays restants.
 */
export interface LangueCatalogue {
  /** Le code ISO 639-1, identité de la langue (« en »). */
  code: string;
  nom: string;
  /** Le code pays du drapeau (« gb »). */
  drapeau: string;
}

export const CATALOGUE_LANGUES: readonly LangueCatalogue[] = [
  { code: 'fr', nom: 'Français', drapeau: 'fr' },
  { code: 'en', nom: 'Anglais', drapeau: 'gb' },
  { code: 'es', nom: 'Espagnol', drapeau: 'es' },
  { code: 'de', nom: 'Allemand', drapeau: 'de' },
  { code: 'pt', nom: 'Portugais', drapeau: 'pt' },
  { code: 'it', nom: 'Italien', drapeau: 'it' },
  { code: 'ru', nom: 'Russe', drapeau: 'ru' },
  { code: 'ar', nom: 'Arabe', drapeau: 'sa' },
  { code: 'zh', nom: 'Chinois', drapeau: 'cn' },
  { code: 'nl', nom: 'Néerlandais', drapeau: 'nl' },
];

export interface Pays {
  code: string;
  nom: string;
}

/** Les pays proposés pour le drapeau d'une « autre langue ». */
export const PAYS: readonly Pays[] = [
  { code: 'za', nom: 'Afrique du Sud' },
  { code: 'dz', nom: 'Algérie' },
  { code: 'ao', nom: 'Angola' },
  { code: 'be', nom: 'Belgique' },
  { code: 'br', nom: 'Brésil' },
  { code: 'cm', nom: 'Cameroun' },
  { code: 'ca', nom: 'Canada' },
  { code: 'cn', nom: 'Chine' },
  { code: 'kr', nom: 'Corée du Sud' },
  { code: 'ci', nom: 'Côte d’Ivoire' },
  { code: 'dk', nom: 'Danemark' },
  { code: 'eg', nom: 'Égypte' },
  { code: 'es', nom: 'Espagne' },
  { code: 'us', nom: 'États-Unis' },
  { code: 'et', nom: 'Éthiopie' },
  { code: 'fi', nom: 'Finlande' },
  { code: 'fr', nom: 'France' },
  { code: 'gh', nom: 'Ghana' },
  { code: 'gr', nom: 'Grèce' },
  { code: 'in', nom: 'Inde' },
  { code: 'id', nom: 'Indonésie' },
  { code: 'ir', nom: 'Iran' },
  { code: 'il', nom: 'Israël' },
  { code: 'it', nom: 'Italie' },
  { code: 'jp', nom: 'Japon' },
  { code: 'ke', nom: 'Kenya' },
  { code: 'ma', nom: 'Maroc' },
  { code: 'mx', nom: 'Mexique' },
  { code: 'ng', nom: 'Nigeria' },
  { code: 'no', nom: 'Norvège' },
  { code: 'nl', nom: 'Pays-Bas' },
  { code: 'pl', nom: 'Pologne' },
  { code: 'pt', nom: 'Portugal' },
  { code: 'gb', nom: 'Royaume-Uni' },
  { code: 'ru', nom: 'Russie' },
  { code: 'sa', nom: 'Arabie saoudite' },
  { code: 'sn', nom: 'Sénégal' },
  { code: 'se', nom: 'Suède' },
  { code: 'ch', nom: 'Suisse' },
  { code: 'tz', nom: 'Tanzanie' },
  { code: 'th', nom: 'Thaïlande' },
  { code: 'tr', nom: 'Turquie' },
  { code: 'ua', nom: 'Ukraine' },
  { code: 'vn', nom: 'Viêt Nam' },
];

/** La langue du catalogue qui porte ce code, s'il y en a une. */
export function langueDuCatalogue(code: string): LangueCatalogue | undefined {
  return CATALOGUE_LANGUES.find((l) => l.code === code.toLowerCase());
}

/**
 * Les drapeaux encore libres pour une « autre langue » : ni ceux du catalogue, ni ceux des langues déjà créées.
 * Rangés par nom de pays.
 */
export function drapeauxRestants(drapeauxPris: readonly string[]): Pays[] {
  const pris = new Set([...CATALOGUE_LANGUES.map((l) => l.drapeau), ...drapeauxPris]);
  return PAYS.filter((p) => !pris.has(p.code)).sort((a, b) => a.nom.localeCompare(b.nom, 'fr'));
}

/**
 * Un code de deux lettres tiré du nom, pour une langue hors catalogue : « Swahili » donne « sw ».
 * Les accents sont retirés ; le directeur peut le corriger.
 */
export function codeDepuisNom(nom: string): string {
  const lettres = nom
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .replace(/[^A-Za-z]/g, '')
    .toLowerCase();
  return lettres.slice(0, 2);
}
