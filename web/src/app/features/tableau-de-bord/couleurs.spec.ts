import { couleursDesLangues } from './couleurs';

const langue = (id: string, couleur: string) => ({ id, couleur });

describe('Couleurs des langues dans les graphiques', () => {
  it('garde la couleur choisie pour chaque langue quand elles sont toutes différentes', () => {
    const couleurs = couleursDesLangues(['de', 'en'], [langue('en', '#1f6feb'), langue('de', '#d1242f')]);
    expect(couleurs.get('en')).toBe('#1f6feb');
    expect(couleurs.get('de')).toBe('#d1242f');
  });

  it('passe à la palette validée quand deux langues affichées se ressemblent, dans l’ordre du référentiel', () => {
    const referentiel = [langue('en', '#6439D2'), langue('de', '#6439d2'), langue('es', '#00b894')];
    const couleurs = couleursDesLangues(['de', 'es', 'en'], referentiel);
    // L'ordre du référentiel, pas le rang : l'anglais garde la même couleur quel que soit son classement.
    expect(couleurs.get('en')).toBe('var(--serie-1)');
    expect(couleurs.get('de')).toBe('var(--serie-2)');
    expect(couleurs.get('es')).toBe('var(--serie-3)');
  });
});
