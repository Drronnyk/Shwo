import { decaler, libelleMoisCourt, libellePeriode, variation } from './periode';

describe('Période du tableau de bord', () => {
  it('nomme le mois, le trimestre et l’année comme on les dit', () => {
    expect(libellePeriode('Mois', '2026-12-01')).toBe('Décembre 2026');
    expect(libellePeriode('Trimestre', '2026-10-01')).toBe('4e trimestre 2026');
    expect(libellePeriode('Trimestre', '2027-01-01')).toBe('1er trimestre 2027');
    expect(libellePeriode('Annee', '2026-01-01')).toBe('Année 2026');
  });

  it('passe à la période d’avant ou d’après, même à cheval sur deux années', () => {
    expect(decaler('Mois', '2027-01-01', -1)).toBe('2026-12-01');
    expect(decaler('Mois', '2026-12-01', 1)).toBe('2027-01-01');
    expect(decaler('Trimestre', '2026-10-01', 1)).toBe('2027-01-01');
    expect(decaler('Trimestre', '2026-04-01', -1)).toBe('2026-01-01');
    expect(decaler('Annee', '2026-01-01', -1)).toBe('2025-01-01');
  });

  it('abrège un mois pour l’axe des courbes', () => {
    expect(libelleMoisCourt(2027, 1)).toBe('janv.');
    expect(libelleMoisCourt(2026, 6)).toBe('juin');
  });
});

describe('Variation d’une période à l’autre', () => {
  it('donne un pourcentage arrondi et son sens', () => {
    expect(variation(112_000, 100_000)).toEqual({ texte: '+12 %', sens: 'hausse' });
    expect(variation(75_000, 100_000)).toEqual({ texte: '−25 %', sens: 'baisse' });
    expect(variation(100_200, 100_000)).toEqual({ texte: '0 %', sens: 'stable' });
  });

  it('ne dit rien quand il n’y a pas de point de comparaison', () => {
    expect(variation(50_000, 0)).toBeNull();
  });
});
