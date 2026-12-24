import { JourSemaine, SessionFormation } from '../../core/modeles';
import type { TonPastille } from '../../shared/ui/pastille';
import { JOURS, enHeure } from '../sites/horaires';

/** La date où le niveau se termine (début + durée). Au format « 2027-06-12 ». */
export function finDuNiveau(debutIso: string, semainesDeCours: number): string | null {
  const [a, m, j] = debutIso.split('-').map(Number);
  if (!a || !m || !j) {
    return null;
  }
  return new Date(Date.UTC(a, m - 1, j + 7 * semainesDeCours)).toISOString().slice(0, 10);
}

/** « 8 h – 10 h 30 » */
export const heuresCreneau = (creneau: { heureDebut: string; heureFin: string }): string =>
  `${enHeure(creneau.heureDebut)} – ${enHeure(creneau.heureFin)}`;

/** « lun., mer., ven. », ou « lun.–ven. » quand au moins trois jours se suivent. */
export function resumeJours(jours: readonly JourSemaine[]): string {
  const rangs = JOURS.map((j, i) => (jours.includes(j.cle) ? i : -1)).filter((i) => i >= 0);
  const suivis = rangs.length >= 3 && rangs.at(-1)! - rangs[0] === rangs.length - 1;
  return suivis
    ? `${JOURS[rangs[0]].court}–${JOURS[rangs.at(-1)!].court}`
    : rangs.map((i) => JOURS[i].court).join(', ');
}

/** « Matin, 8 h – 10 h 30 · lun., mer. », avec ce qui est réglé ; null si rien ne l'est. */
export function resumeEmploiDuTemps(session: Pick<SessionFormation, 'creneau' | 'jours'>): string | null {
  const morceaux = [
    session.creneau ? `${session.creneau.nom}, ${heuresCreneau(session.creneau)}` : null,
    session.jours.length > 0 ? resumeJours(session.jours) : null,
  ].filter((m) => m !== null);
  return morceaux.length > 0 ? morceaux.join(' · ') : null;
}

/** « 12 inscrits sur 15 », ou « 12 inscrits » sans limite de places. */
export function resumePlaces(session: Pick<SessionFormation, 'places' | 'placesPrises'>): string {
  const inscrits = `${session.placesPrises} ${session.placesPrises > 1 ? 'inscrits' : 'inscrit'}`;
  return session.places === null ? inscrits : `${inscrits} sur ${session.places}`;
}

/** « 1 fermeture », « 2 fermetures » : jours fériés et congés qui tombent sur un cours. */
export const resumeFermetures = (nombre: number): string => `${nombre} ${nombre > 1 ? 'fermetures' : 'fermeture'}`;

/** « 3 places restantes », « Complète », ou « Places illimitées ». */
export function placesRestantes(session: Pick<SessionFormation, 'places' | 'placesPrises'>): string {
  if (session.places === null) {
    return 'Places illimitées';
  }
  const restantes = session.places - session.placesPrises;
  return restantes <= 0 ? 'Complète' : restantes === 1 ? '1 place restante' : `${restantes} places restantes`;
}

export const estComplete = (session: Pick<SessionFormation, 'places' | 'placesPrises'>): boolean =>
  session.places !== null && session.placesPrises >= session.places;

/** L'état des inscriptions, en un mot : ce que l'on cherche d'abord en ouvrant la liste. */
export function etatInscriptions(session: SessionFormation): { libelle: string; ton: TonPastille } {
  if (session.etat === 'Terminee') {
    return { libelle: 'Terminée', ton: 'neutre' };
  }
  if (estComplete(session)) {
    return { libelle: 'Complète', ton: 'alerte' };
  }
  if (session.inscriptionsFermees) {
    return { libelle: 'Inscriptions fermées', ton: 'neutre' };
  }
  if (session.prix === null) {
    return { libelle: 'Prix à fixer', ton: 'attente' };
  }
  return session.refus === null ? { libelle: 'Inscriptions ouvertes', ton: 'actif' } : { libelle: 'Délai dépassé', ton: 'neutre' };
}

const ORDRE_ETATS = { EnCours: 0, AVenir: 1, Terminee: 2 } as const;

/** En cours, puis à venir, puis terminées ; par date de début dans chaque groupe. */
export const comparerSessions = (a: SessionFormation, b: SessionFormation): number =>
  ORDRE_ETATS[a.etat] - ORDRE_ETATS[b.etat] || a.dateDebut.localeCompare(b.dateDebut);
