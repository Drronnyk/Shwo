import { unMoisApres } from './dates';

describe('unMoisApres', () => {
  it('garde le même jour, et change d’année en décembre', () => {
    expect(unMoisApres('2027-01-15')).toBe('2027-02-15');
    expect(unMoisApres('2026-12-24')).toBe('2027-01-24');
  });

  it('s’arrête au dernier jour d’un mois plus court', () => {
    expect(unMoisApres('2027-01-31')).toBe('2027-02-28');
    expect(unMoisApres('2028-01-31')).toBe('2028-02-29');
  });
});
