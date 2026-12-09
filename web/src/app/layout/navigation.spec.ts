import { navigationPour } from './navigation';

describe('Navigation', () => {
  const libelles = (role: Parameters<typeof navigationPour>[0]) =>
    navigationPour(role).map((s) => [s.titre, s.entrees.map((e) => e.libelle)]);

  it('donne au directeur toutes les sections, référentiel et administration compris', () => {
    const titres = navigationPour('Directeur').map((s) => s.titre);
    expect(titres).toEqual(['Pilotage', 'Guichet', 'Référentiel', 'Administration']);
  });

  it('retire à l’enseignant les finances et les sections du directeur', () => {
    expect(libelles('Enseignant')).toEqual([
      ['Pilotage', ['Accueil']],
      ['Guichet', ['Apprenants']],
    ]);
  });

  it('donne à la secrétaire l’inscription et les impayés, sans le tableau de bord', () => {
    expect(libelles('Secretaire')).toEqual([
      ['Pilotage', ['Accueil']],
      ['Guichet', ['Apprenants', 'Nouvel apprenant', 'Impayés']],
    ]);
  });

  it('marque les écrans pas encore construits, sans lien', () => {
    const bientot = navigationPour('Directeur')
      .flatMap((s) => s.entrees)
      .filter((e) => e.lien === null)
      .map((e) => e.libelle);
    expect(bientot).toEqual(['Tableau de bord', 'Sites', 'Langues et tarifs', 'Personnel']);
  });
});
