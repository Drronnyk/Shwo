import { HoraireSite, JourSemaine } from '../../core/modeles';

/** Les jours de la semaine, du lundi au dimanche, tels que l'API les nomme (« Monday ») et qu'on les dit. */
export const JOURS: { cle: JourSemaine; nom: string; court: string }[] = [
  { cle: 'Monday', nom: 'lundi', court: 'lun.' },
  { cle: 'Tuesday', nom: 'mardi', court: 'mar.' },
  { cle: 'Wednesday', nom: 'mercredi', court: 'mer.' },
  { cle: 'Thursday', nom: 'jeudi', court: 'jeu.' },
  { cle: 'Friday', nom: 'vendredi', court: 'ven.' },
  { cle: 'Saturday', nom: 'samedi', court: 'sam.' },
  { cle: 'Sunday', nom: 'dimanche', court: 'dim.' },
];

/** « 08:00:00 » → « 8 h », « 18:30:00 » → « 18 h 30 ». */
export function enHeure(heure: string): string {
  const [h, m] = heure.split(':').map(Number);
  return m ? `${h} h ${String(m).padStart(2, '0')}` : `${h} h`;
}

/**
 * Les horaires en une ligne, les jours consécutifs aux mêmes heures regroupés :
 * « lun.–ven. 8 h – 18 h · sam. 8 h – 13 h ».
 */
export function resumeHoraires(horaires: readonly HoraireSite[] | undefined | null): string {
  const tries = [...(horaires ?? [])].sort(
    (a, b) => JOURS.findIndex((j) => j.cle === a.jour) - JOURS.findIndex((j) => j.cle === b.jour),
  );
  if (tries.length === 0) {
    return 'Horaires non renseignés';
  }

  const groupes: { debut: number; fin: number; ouverture: string; fermeture: string }[] = [];
  for (const horaire of tries) {
    const rang = JOURS.findIndex((j) => j.cle === horaire.jour);
    const dernier = groupes.at(-1);
    if (dernier && dernier.fin === rang - 1 && dernier.ouverture === horaire.ouverture && dernier.fermeture === horaire.fermeture) {
      dernier.fin = rang;
    } else {
      groupes.push({ debut: rang, fin: rang, ouverture: horaire.ouverture, fermeture: horaire.fermeture });
    }
  }

  return groupes
    .map((g) => {
      const jours = g.debut === g.fin ? JOURS[g.debut].court : `${JOURS[g.debut].court}–${JOURS[g.fin].court}`;
      return `${jours} ${enHeure(g.ouverture)} – ${enHeure(g.fermeture)}`;
    })
    .join(' · ');
}
