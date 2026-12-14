import { bornesPeriode, iso } from './periodes';

describe('Périodes du journal des encaissements', () => {
  // Un mercredi.
  const aujourdHui = new Date(2027, 4, 19);

  it('donne le jour, la semaine du lundi au dimanche, le mois et le mois dernier', () => {
    expect(bornesPeriode('aujourdhui', aujourdHui)).toEqual({ du: '2027-05-19', au: '2027-05-19' });
    expect(bornesPeriode('semaine', aujourdHui)).toEqual({ du: '2027-05-17', au: '2027-05-23' });
    expect(bornesPeriode('mois', aujourdHui)).toEqual({ du: '2027-05-01', au: '2027-05-31' });
    expect(bornesPeriode('mois-dernier', aujourdHui)).toEqual({ du: '2027-04-01', au: '2027-04-30' });
  });

  it('commence la semaine au lundi même un dimanche', () => {
    expect(bornesPeriode('semaine', new Date(2027, 4, 23))).toEqual({ du: '2027-05-17', au: '2027-05-23' });
  });

  it('passe le changement d’année pour le mois dernier', () => {
    expect(bornesPeriode('mois-dernier', new Date(2027, 0, 10))).toEqual({ du: '2026-12-01', au: '2026-12-31' });
  });

  it('ne borne rien pour « toutes les dates »', () => {
    expect(bornesPeriode('tout', aujourdHui)).toEqual({ du: undefined, au: undefined });
  });

  it('écrit une date du calendrier sans passer par le fuseau horaire', () => {
    expect(iso(new Date(2027, 0, 5))).toBe('2027-01-05');
  });
});
