import { Recherche } from './recherche';

describe('Recherche d’une personne', () => {
  const aicha = ['Mbarga', 'Aïcha', '+237677987654'] as const;

  it('trouve un nom sans accent ni majuscule, dans un sens ou dans l’autre', () => {
    expect(Recherche.correspond(...aicha, 'aicha')).toBe(true);
    expect(Recherche.correspond(...aicha, 'MBARGA aï')).toBe(true);
    expect(Recherche.correspond(...aicha, 'Paul')).toBe(false);
  });

  it('trouve un téléphone par au moins deux chiffres, espaces ignorés', () => {
    expect(Recherche.correspond(...aicha, '677 98')).toBe(true);
    expect(Recherche.correspond(...aicha, '7')).toBe(false);
  });

  it('garde tout le monde quand rien n’est tapé', () => {
    expect(Recherche.correspond(...aicha, '  ')).toBe(true);
  });
});
