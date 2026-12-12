import { compacter, graduations, part } from './echelles';

describe('Chiffres des graphiques', () => {
  it('compacte les montants des axes', () => {
    expect(compacter(0)).toBe('0');
    expect(compacter(950)).toBe('950');
    expect(compacter(25_000)).toBe('25 k');
    expect(compacter(1_250_000)).toBe('1,25 M');
    expect(compacter(2_000_000)).toBe('2 M');
  });

  it('gradue un axe avec des valeurs rondes qui couvrent le maximum', () => {
    expect(graduations(0)).toEqual([0, 1]);
    expect(graduations(7)).toEqual([0, 2, 4, 6, 8]);
    expect(graduations(430_000)).toEqual([0, 100_000, 200_000, 300_000, 400_000, 500_000]);
    expect(graduations(1_000_000)).toEqual([0, 200_000, 400_000, 600_000, 800_000, 1_000_000]);
  });

  it('calcule une part en pour cent, sans diviser par zéro', () => {
    expect(part(1, 3)).toBe(33);
    expect(part(0, 0)).toBe(0);
  });
});
