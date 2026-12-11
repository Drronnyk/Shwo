import { CATALOGUE_LANGUES, codeDepuisNom, drapeauxRestants, langueDuCatalogue } from './catalogue-langues';

describe('Catalogue des langues', () => {
  it('propose dix langues, chacune avec son propre code et son propre drapeau', () => {
    expect(CATALOGUE_LANGUES).toHaveLength(10);
    expect(new Set(CATALOGUE_LANGUES.map((l) => l.code)).size).toBe(10);
    expect(new Set(CATALOGUE_LANGUES.map((l) => l.drapeau)).size).toBe(10);
  });

  it('lie le drapeau au nom : l’anglais porte le drapeau britannique', () => {
    expect(langueDuCatalogue('EN')).toEqual({ code: 'en', nom: 'Anglais', drapeau: 'gb' });
    expect(langueDuCatalogue('sw')).toBeUndefined();
  });

  it('ne propose pour une autre langue que les drapeaux encore libres, rangés par pays', () => {
    const restants = drapeauxRestants(['cm']);
    const codes = restants.map((p) => p.code);

    expect(codes).not.toContain('gb');
    expect(codes).not.toContain('de');
    expect(codes).not.toContain('cm');
    expect(codes).toContain('tz');
    expect(restants[0].nom.localeCompare(restants[1].nom, 'fr')).toBeLessThan(0);
  });

  it('tire un code de deux lettres du nom, sans accents', () => {
    expect(codeDepuisNom('Swahili')).toBe('sw');
    expect(codeDepuisNom('  Éwé ')).toBe('ew');
  });
});
