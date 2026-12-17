import { motDePasseConforme, reglesMotDePasse } from './mot-de-passe';

describe('Règles du mot de passe', () => {
  it('coche chaque règle respectée et laisse les autres', () => {
    const regles = reglesMotDePasse('bienvenue');

    expect(regles.filter((r) => r.respectee).map((r) => r.libelle)).toEqual(['Une lettre minuscule']);
  });

  it('accepte un mot de passe qui respecte les cinq règles', () => {
    expect(motDePasseConforme('Bienvenue2027!')).toBe(true);
  });

  it.each([
    ['Court1!a', 'trop court'],
    ['bienvenue2027!', 'sans majuscule'],
    ['BIENVENUE2027!', 'sans minuscule'],
    ['Bienvenue-ici!', 'sans chiffre'],
    ['Bienvenue2027', 'sans caractère spécial'],
  ])('refuse « %s » (%s)', (motDePasse) => {
    expect(motDePasseConforme(motDePasse)).toBe(false);
  });
});
