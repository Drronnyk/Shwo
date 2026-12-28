/**
 * Beaucoup de comptes ne portent que l'adresse e-mail : c'est d'elle qu'on tire de quoi saluer la personne
 * et dessiner son avatar. Une adresse de fonction (« directeur@… ») ne donne pas de prénom.
 */
const ADRESSES_DE_FONCTION = ['directeur', 'direction', 'secretaire', 'secretariat', 'accueil', 'admin', 'contact', 'enseignant'];

function partieLocale(email: string): string {
  return email.split('@')[0]?.trim().toLowerCase() ?? '';
}

/** « jean-paul.essomba@shwo.cm » → « Jean-Paul ». Null si l'adresse ne ressemble pas à un prénom. */
export function prenomDepuisEmail(email: string): string | null {
  const premier = partieLocale(email).split(/[._]/)[0] ?? '';
  if (premier.length < 2 || /\d/.test(premier) || ADRESSES_DE_FONCTION.includes(premier)) {
    return null;
  }
  return premier
    .split('-')
    .map((morceau) => morceau.charAt(0).toUpperCase() + morceau.slice(1))
    .join('-');
}

/**
 * Le prénom seul, pour saluer. Un directeur activé avant que le prénom soit demandé à part n'a qu'un nom complet
 * (« Giada Esperanza ») : on en prend le premier mot. À défaut, le prénom tiré de l'adresse.
 */
export function prenomASaluer(
  utilisateur: { prenom?: string | null; nom?: string | null; email: string } | null | undefined,
): string | null {
  return utilisateur?.prenom || utilisateur?.nom?.trim().split(/\s+/)[0] || prenomDepuisEmail(utilisateur?.email ?? '');
}

/** « jean.essomba@… » → « JE », « awa@… » → « AW ». */
export function initiales(email: string): string {
  const morceaux = partieLocale(email).split(/[._-]/).filter(Boolean);
  if (morceaux.length === 0) {
    return '?';
  }
  const lettres = morceaux.length > 1 ? morceaux[0][0] + morceaux[1][0] : morceaux[0].slice(0, 2);
  return lettres.toUpperCase();
}

/** « Aïcha », « Mbarga » → « AM ». */
export function initialesDuNom(prenom: string, nom: string): string {
  const premiere = (texte: string) => texte.trim().charAt(0).toUpperCase();
  return `${premiere(prenom)}${premiere(nom)}` || '?';
}
