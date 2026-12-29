import { Langue, Niveau, NiveauLangue, PreparationSite, Tarif } from './modeles';

/** Les six niveaux du CECRL, du débutant au plus avancé. */
export const NIVEAUX: readonly Niveau[] = ['A1', 'A2', 'B1', 'B2', 'C1', 'C2'];

/** Le libellé d'un niveau CECRL, pour aider qui ne les connaît pas par cœur. */
export const LIBELLES_NIVEAUX: Record<Niveau, string> = {
  A1: 'Découverte',
  A2: 'Survie',
  B1: 'Seuil',
  B2: 'Avancé',
  C1: 'Autonome',
  C2: 'Maîtrise',
};

/** Le prix d'un niveau d'une langue sur un site, s'il est fixé. */
export function tarifDe(tarifs: readonly Tarif[], langueId: string, siteId: string, niveau: Niveau): Tarif | undefined {
  return tarifs.find((t) => t.langueId === langueId && t.siteId === siteId && t.niveau === niveau);
}

/** Les niveaux d'une langue qu'un site propose : ceux auxquels il a donné un prix. */
export function niveauxProposes(langue: Langue, tarifs: readonly Tarif[], siteId: string): NiveauLangue[] {
  return langue.niveaux.filter((n) => tarifDe(tarifs, langue.id, siteId, n.niveau));
}

/**
 * La même règle que le serveur : une langue est prête sur un site quand elle y est ouverte et qu'au moins un de
 * ses niveaux y a un prix. Le site ne propose que ces niveaux-là : un centre peut n'en ouvrir que trois sur cinq.
 */
export function preparation(langue: Langue, tarifs: readonly Tarif[], siteId: string): PreparationSite {
  const ouverte = langue.sitesActifs.includes(siteId);
  const sansNiveau = langue.niveaux.length === 0;
  const proposes = niveauxProposes(langue, tarifs, siteId).map((n) => n.niveau);
  return { siteId, ouverte, sansNiveau, niveauxProposes: proposes, prete: ouverte && proposes.length > 0 };
}

/** Les langues qu'une secrétaire peut proposer à l'inscription sur ce site. */
export function languesPretes(langues: readonly Langue[], tarifs: readonly Tarif[], siteId: string): Langue[] {
  return langues.filter((l) => preparation(l, tarifs, siteId).prete);
}

/** Ce qui manque, en une phrase : « Fermée », « Aucun niveau », « Aucun prix ». */
export function cequiManque(p: PreparationSite): string | null {
  if (!p.ouverte) {
    return 'Fermée sur ce site';
  }
  if (p.sansNiveau) {
    return 'Aucun niveau';
  }
  return p.prete ? null : 'Aucun prix sur ce site';
}

/** « A1 à B2 » quand les niveaux se suivent, sinon « A1, B1, C1 ». */
export function plageNiveaux(niveaux: readonly NiveauLangue[]): string {
  if (niveaux.length === 0) {
    return 'Aucun niveau';
  }
  const rangs = niveaux.map((n) => NIVEAUX.indexOf(n.niveau));
  const suivis = rangs.every((r, i) => i === 0 || r === rangs[i - 1] + 1);
  if (niveaux.length === 1) {
    return niveaux[0].niveau;
  }
  return suivis
    ? `${niveaux[0].niveau} à ${niveaux[niveaux.length - 1].niveau}`
    : niveaux.map((n) => n.niveau).join(', ');
}

/** « 12 semaines », « 1 semaine ». */
export function semaines(n: number): string {
  return `${n} semaine${n > 1 ? 's' : ''}`;
}
