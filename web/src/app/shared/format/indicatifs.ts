import type { AbstractControl, ValidationErrors } from '@angular/forms';
/**
 * Les indicatifs téléphoniques des pays (UIT-T E.164), par code ISO 3166-1 alpha-2.
 * Les noms de pays ne sont pas stockés ici : le navigateur les donne en français (Intl.DisplayNames).
 * Les pays du plan nord-américain partagent le +1 : on garde leur indicatif complet (Jamaïque : 1876).
 */
const INDICATIFS_PAR_PAYS =
  'AF93 AL355 DZ213 AD376 AO244 AG1268 AR54 AM374 AU61 AT43 AZ994 BS1242 BH973 BD880 BB1246 BY375 BE32 BZ501 '
  + 'BJ229 BT975 BO591 BA387 BW267 BR55 BN673 BG359 BF226 BI257 KH855 CM237 CA1 CV238 CF236 TD235 CL56 CN86 CO57 '
  + 'KM269 CG242 CD243 CR506 CI225 HR385 CU53 CY357 CZ420 DK45 DJ253 DM1767 DO1809 EC593 EG20 SV503 GQ240 ER291 '
  + 'EE372 SZ268 ET251 FJ679 FI358 FR33 GA241 GM220 GE995 DE49 GH233 GR30 GD1473 GT502 GN224 GW245 GY592 HT509 '
  + 'HN504 HK852 HU36 IS354 IN91 ID62 IR98 IQ964 IE353 IL972 IT39 JM1876 JP81 JO962 KZ7 KE254 KI686 KW965 KG996 '
  + 'LA856 LV371 LB961 LS266 LR231 LY218 LI423 LT370 LU352 MO853 MG261 MW265 MY60 MV960 ML223 MT356 MH692 MR222 '
  + 'MU230 MX52 FM691 MD373 MC377 MN976 ME382 MA212 MZ258 MM95 NA264 NR674 NP977 NL31 NZ64 NI505 NE227 NG234 '
  + 'KP850 MK389 NO47 OM968 PK92 PW680 PS970 PA507 PG675 PY595 PE51 PH63 PL48 PT351 PR1787 QA974 RE262 RO40 RU7 '
  + 'RW250 KN1869 LC1758 VC1784 WS685 SM378 ST239 SA966 SN221 RS381 SC248 SL232 SG65 SK421 SI386 SB677 SO252 ZA27 '
  + 'KR82 SS211 ES34 LK94 SD249 SR597 SE46 CH41 SY963 TW886 TJ992 TZ255 TH66 TL670 TG228 TO676 TT1868 TN216 TR90 '
  + 'TM993 TV688 UG256 UA380 AE971 GB44 US1 UY598 UZ998 VU678 VA379 VE58 VN84 YE967 ZM260 ZW263 GP590 MQ596 GF594 '
  + 'YT262 NC687 PF689';

/** Les pays les plus fréquents au centre, affichés en tête de liste. */
const FREQUENTS = ['CM', 'NG', 'TD', 'GA', 'CG', 'CF', 'GQ', 'FR'];

export const INDICATIF_PAR_DEFAUT = '237';

export interface Pays {
  /** Code ISO à deux lettres : « CM ». */
  iso: string;
  /** Le nom en français : « Cameroun ». */
  nom: string;
  /** Les chiffres de l'indicatif, sans le + : « 237 ». */
  indicatif: string;
  frequent: boolean;
}

const nomsDesPays = new Intl.DisplayNames(['fr'], { type: 'region' });

const sansAccents = (texte: string): string => texte.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();

/** Les fréquents d'abord (dans l'ordre de FREQUENTS), puis tous les autres par ordre alphabétique. */
export const PAYS: readonly Pays[] = INDICATIFS_PAR_PAYS.split(' ')
  .map((entree) => {
    const iso = entree.slice(0, 2);
    return { iso, nom: nomsDesPays.of(iso) ?? iso, indicatif: entree.slice(2), frequent: FREQUENTS.includes(iso) };
  })
  .sort((a, b) =>
    a.frequent !== b.frequent
      ? (a.frequent ? -1 : 1)
      : a.frequent
        ? FREQUENTS.indexOf(a.iso) - FREQUENTS.indexOf(b.iso)
        : a.nom.localeCompare(b.nom, 'fr'),
  );

/** Le pays d'un indicatif. Pour le +1 partagé, les États-Unis ; pour le +7, la Russie. */
export function paysDeLIndicatif(indicatif: string): Pays | undefined {
  const prefere: Record<string, string> = { '1': 'US', '7': 'RU', '262': 'RE', '590': 'GP' };
  return PAYS.find((p) => p.iso === prefere[indicatif]) ?? PAYS.find((p) => p.indicatif === indicatif);
}

/** Cherche par nom (sans accents ni majuscules), par code ISO ou par indicatif (« 33 », « +33 »). */
export function chercherPays(texte: string): Pays[] {
  const cherche = sansAccents(texte.trim());
  if (!cherche) {
    return [...PAYS];
  }
  const chiffres = cherche.replace(/^\+/, '');
  return PAYS.filter(
    (p) => sansAccents(p.nom).includes(cherche) || p.iso.toLowerCase() === cherche || (/^\d+$/.test(chiffres) && p.indicatif.startsWith(chiffres)),
  );
}

/**
 * Sépare un numéro enregistré (« +33612345678 ») en indicatif et numéro national.
 * On prend l'indicatif connu le plus long qui convient : « +1876… » est la Jamaïque, pas les États-Unis.
 */
export function decouperTelephone(numero: string): { indicatif: string; national: string } {
  const chiffres = numero.replace(/\D/g, '');
  if (!numero.trim().startsWith('+')) {
    return { indicatif: INDICATIF_PAR_DEFAUT, national: chiffres };
  }
  const indicatif = PAYS.map((p) => p.indicatif)
    .filter((i) => chiffres.startsWith(i))
    .sort((a, b) => b.length - a.length)[0];
  return indicatif
    ? { indicatif, national: chiffres.slice(indicatif.length) }
    : { indicatif: INDICATIF_PAR_DEFAUT, national: chiffres };
}

/** Même règle que le domaine : 9 chiffres en 6 ou 2 au Cameroun ; ailleurs 8 à 15 chiffres, indicatif compris. */
export function numeroValide(indicatif: string, national: string): boolean {
  const chiffres = national.replace(/[\s.\-()]/g, '');
  if (!/^\d+$/.test(chiffres)) {
    return false;
  }
  if (indicatif === INDICATIF_PAR_DEFAUT) {
    return /^[62]\d{8}$/.test(chiffres);
  }
  const longueur = indicatif.length + chiffres.length;
  return longueur >= 8 && longueur <= 15;
}

export const telephoneInternational = (indicatif: string, national: string): string => `+${indicatif}${national.replace(/\D/g, '')}`;

/** Le numéro tapé, vérifié selon l'indicatif choisi : même règle que le serveur, qui fait la vérification finale. */
export function telephoneValide(groupe: AbstractControl): ValidationErrors | null {
  const { indicatif, telephone } = groupe.value as { indicatif: string; telephone: string };
  return !telephone || numeroValide(indicatif, telephone) ? null : { telephone: true };
}

export const exempleTelephone = (indicatif: string): string =>
  indicatif === INDICATIF_PAR_DEFAUT ? '6 77 12 34 56' : 'Numéro sans l’indicatif';

/** Le message d'un numéro manquant ou refusé. */
export const erreurDeTelephone = (indicatif: string, telephone: string): string =>
  !telephone
    ? 'Saisissez un numéro de téléphone.'
    : indicatif === INDICATIF_PAR_DEFAUT
      ? 'Saisissez un numéro camerounais de 9 chiffres commençant par 6 ou 2, par exemple 6 77 12 34 56.'
      : 'Ce numéro est trop court ou trop long pour un numéro international : vérifiez-le.';
