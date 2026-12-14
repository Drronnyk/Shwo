/** Les périodes proposées au-dessus du journal : la caisse du jour, de la semaine, du mois. */
export type ClePeriode = 'tout' | 'aujourdhui' | 'semaine' | 'mois' | 'mois-dernier' | 'personnalisee';

export const PERIODES: { cle: ClePeriode; libelle: string }[] = [
  { cle: 'tout', libelle: 'Toutes les dates' },
  { cle: 'aujourdhui', libelle: 'Aujourd’hui' },
  { cle: 'semaine', libelle: 'Cette semaine' },
  { cle: 'mois', libelle: 'Ce mois' },
  { cle: 'mois-dernier', libelle: 'Le mois dernier' },
  { cle: 'personnalisee', libelle: 'Entre deux dates' },
];

/** « 2027-01-05 » : la date du calendrier local, sans détour par UTC (qui décalerait d'un jour). */
export function iso(date: Date): string {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
}

/** Les bornes incluses d'une période prédéfinie ; « tout » et « personnalisee » n'en imposent aucune. */
export function bornesPeriode(cle: ClePeriode, aujourdHui: Date): { du?: string; au?: string } {
  const a = aujourdHui.getFullYear();
  const m = aujourdHui.getMonth();
  const j = aujourdHui.getDate();
  switch (cle) {
    case 'aujourdhui':
      return { du: iso(aujourdHui), au: iso(aujourdHui) };
    case 'semaine': {
      // Au Cameroun comme en France, la semaine commence le lundi.
      const depuisLundi = (aujourdHui.getDay() + 6) % 7;
      return { du: iso(new Date(a, m, j - depuisLundi)), au: iso(new Date(a, m, j - depuisLundi + 6)) };
    }
    case 'mois':
      return { du: iso(new Date(a, m, 1)), au: iso(new Date(a, m + 1, 0)) };
    case 'mois-dernier':
      return { du: iso(new Date(a, m - 1, 1)), au: iso(new Date(a, m, 0)) };
    default:
      return { du: undefined, au: undefined };
  }
}
