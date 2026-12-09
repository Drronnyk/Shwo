import { pagesAffichees, plageAffichee } from './pagination';

describe('Pagination', () => {
  it('montre toutes les pages quand il y en a peu', () => {
    expect(pagesAffichees(2, 5)).toEqual([1, 2, 3, 4, 5]);
  });

  it('garde la première, la dernière et les voisines de la page courante', () => {
    expect(pagesAffichees(6, 12)).toEqual([1, '…', 5, 6, 7, '…', 12]);
    expect(pagesAffichees(1, 12)).toEqual([1, 2, 3, '…', 12]);
    expect(pagesAffichees(12, 12)).toEqual([1, '…', 10, 11, 12]);
  });

  it('ne met pas de points de suspension pour une seule page cachée', () => {
    expect(pagesAffichees(4, 8)).toEqual([1, 2, 3, 4, 5, '…', 8]);
  });

  it('dit quelles lignes sont affichées', () => {
    expect(plageAffichee(1, 15, 127)).toBe('1 à 15 sur 127');
    expect(plageAffichee(9, 15, 127)).toBe('121 à 127 sur 127');
    expect(plageAffichee(1, 15, 0)).toBe('Aucun apprenant');
  });
});
