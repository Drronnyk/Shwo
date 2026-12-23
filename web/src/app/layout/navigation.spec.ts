import { navigationPour } from './navigation';

describe('Navigation', () => {
  const libelles = (role: Parameters<typeof navigationPour>[0]) =>
    navigationPour(role).map((s) => [s.titre, s.entrees.map((e) => e.libelle)]);

  it('donne au directeur toutes les sections, référentiel et administration compris', () => {
    const titres = navigationPour('Directeur').map((s) => s.titre);
    expect(titres).toEqual(['Pilotage', 'Guichet', 'Référentiel', 'Administration']);
  });

  it('donne au directeur les onze onglets de l’application, dans l’ordre', () => {
    expect(libelles('Directeur')).toEqual([
      ['Pilotage', ['Accueil', 'Tableau de bord']],
      ['Guichet', ['Apprenants', 'Inscriptions', 'Encaissements', 'Impayés', 'Documents']],
      ['Référentiel', ['Sites', 'Langues']],
      ['Administration', ['Personnel', 'Paramètres']],
    ]);
  });

  it('donne une icône différente à chaque onglet', () => {
    const icones = navigationPour('Directeur').flatMap((s) => s.entrees.map((e) => e.icone));
    expect(new Set(icones).size).toBe(icones.length);
  });

  it('retire à l’enseignant les finances et les sections du directeur', () => {
    expect(libelles('Enseignant')).toEqual([
      ['Pilotage', ['Accueil']],
      ['Guichet', ['Apprenants']],
    ]);
  });

  it('donne à la secrétaire le tableau de bord de son site, l’inscription, les encaissements, les impayés, les documents et les langues en lecture', () => {
    expect(libelles('Secretaire')).toEqual([
      ['Pilotage', ['Accueil', 'Tableau de bord']],
      ['Guichet', ['Apprenants', 'Inscriptions', 'Encaissements', 'Impayés', 'Documents']],
      ['Référentiel', ['Langues']],
    ]);
  });

  it('n’a plus d’écran pas encore construit : chaque onglet mène quelque part', () => {
    const bientot = navigationPour('Directeur')
      .flatMap((s) => s.entrees)
      .filter((e) => e.lien === null)
      .map((e) => e.libelle);
    expect(bientot).toEqual([]);
  });

  it('n’affiche la section Plateforme qu’à l’administrateur de la plateforme', () => {
    expect(navigationPour('Directeur').map((s) => s.titre)).not.toContain('Plateforme');
    const admin = navigationPour('Directeur', true);
    expect(admin.at(-1)?.titre).toBe('Plateforme');
    expect(admin.at(-1)?.entrees.map((e) => [e.libelle, e.lien])).toEqual([['Centres', '/plateforme/centres']]);
  });
});
