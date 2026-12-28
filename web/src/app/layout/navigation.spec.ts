import { navigationPour, piedPour } from './navigation';

describe('Navigation', () => {
  const libelles = (role: Parameters<typeof navigationPour>[0]) =>
    navigationPour(role).map((s) => [s.titre, s.entrees.map((e) => e.libelle)]);

  it('donne au directeur toutes les sections, référentiel et administration compris', () => {
    const titres = navigationPour('Directeur').map((s) => s.titre);
    expect(titres).toEqual(['Pilotage', 'Guichet', 'Référentiel', 'Administration']);
  });

  it('donne au directeur les onglets de l’application, dans l’ordre', () => {
    expect(libelles('Directeur')).toEqual([
      ['Pilotage', ['Accueil', 'Tableau de bord']],
      ['Guichet', ['Apprenants', 'Inscriptions', 'Sessions', 'Encaissements', 'Impayés', 'Documents']],
      ['Référentiel', ['Sites', 'Langues', 'Certifications et examens']],
      ['Administration', ['Personnel']],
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

  it('donne à la secrétaire le tableau de bord de son site, l’inscription, les sessions, les finances, les documents, les langues et les examens', () => {
    expect(libelles('Secretaire')).toEqual([
      ['Pilotage', ['Accueil', 'Tableau de bord']],
      ['Guichet', ['Apprenants', 'Inscriptions', 'Sessions', 'Encaissements', 'Impayés', 'Documents']],
      ['Référentiel', ['Langues', 'Certifications et examens']],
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
    expect(admin.at(-1)?.entrees.map((e) => [e.libelle, e.lien])).toEqual([
      ['Centres', '/plateforme/centres'],
      ['Factures', '/plateforme/factures'],
      ['Forfaits et tarifs', '/plateforme/forfaits'],
      ['Atelier des composants', '/atelier'],
    ]);
  });

  it('garde les Paramètres au pied du menu, pour le directeur seul', () => {
    expect(piedPour('Directeur').map((e) => [e.libelle, e.lien])).toEqual([['Paramètres', '/parametres']]);
    expect(piedPour('Secretaire')).toEqual([]);
    expect(piedPour('Enseignant')).toEqual([]);
  });
});
