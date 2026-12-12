import type { PeriodeTableau } from '../../core/modeles';

const MOIS = ['janvier', 'février', 'mars', 'avril', 'mai', 'juin', 'juillet', 'août', 'septembre', 'octobre', 'novembre', 'décembre'];
const MOIS_COURTS = ['janv.', 'févr.', 'mars', 'avr.', 'mai', 'juin', 'juil.', 'août', 'sept.', 'oct.', 'nov.', 'déc.'];
const DUREE_EN_MOIS: Record<PeriodeTableau, number> = { Mois: 1, Trimestre: 3, Annee: 12 };

/** « AAAA-MM-JJ » lu sans fuseau : la date du calendrier, pas un instant. */
function lire(iso: string): { annee: number; mois: number } {
  const [annee, mois] = iso.split('-').map(Number);
  return { annee, mois };
}

/** « Décembre 2026 », « 4e trimestre 2026 », « Année 2026 ». */
export function libellePeriode(periode: PeriodeTableau, debutIso: string): string {
  const { annee, mois } = lire(debutIso);
  if (periode === 'Annee') {
    return `Année ${annee}`;
  }
  if (periode === 'Trimestre') {
    const numero = Math.floor((mois - 1) / 3) + 1;
    return `${numero === 1 ? '1er' : `${numero}e`} trimestre ${annee}`;
  }
  const nom = MOIS[mois - 1];
  return `${nom.charAt(0).toUpperCase()}${nom.slice(1)} ${annee}`;
}

/** Le premier jour de la période d'avant (sens −1) ou d'après (+1). */
export function decaler(periode: PeriodeTableau, debutIso: string, sens: -1 | 1): string {
  const { annee, mois } = lire(debutIso);
  const index = annee * 12 + (mois - 1) + sens * DUREE_EN_MOIS[periode];
  const nouvelleAnnee = Math.floor(index / 12);
  const nouveauMois = (index % 12) + 1;
  return `${nouvelleAnnee}-${String(nouveauMois).padStart(2, '0')}-01`;
}

export const libelleMoisCourt = (_annee: number, mois: number): string => MOIS_COURTS[mois - 1];

export const libelleMoisLong = (annee: number, mois: number): string => `${MOIS[mois - 1]} ${annee}`;

export interface Variation {
  texte: string;
  sens: 'hausse' | 'baisse' | 'stable';
}

/** « +12 % » par rapport à la période d'avant ; rien si elle n'a rien donné (pas de point de comparaison). */
export function variation(actuel: number, precedent: number): Variation | null {
  if (precedent <= 0) {
    return null;
  }
  const pourcent = Math.round(((actuel - precedent) / precedent) * 100);
  if (pourcent === 0) {
    return { texte: '0 %', sens: 'stable' };
  }
  return pourcent > 0 ? { texte: `+${pourcent} %`, sens: 'hausse' } : { texte: `−${-pourcent} %`, sens: 'baisse' };
}
