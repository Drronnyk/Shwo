/**
 * Les numéros à afficher sous une liste : la première et la dernière page, la page courante et
 * ses voisines, et « … » à la place des pages sautées (seulement s'il en manque plus d'une).
 */
export function pagesAffichees(page: number, nombreDePages: number): (number | '…')[] {
  const gardees = new Set([1, nombreDePages, page - 1, page, page + 1]);
  if (page <= 3) {
    [2, 3].forEach((p) => gardees.add(p));
  }
  if (page >= nombreDePages - 2) {
    [nombreDePages - 2, nombreDePages - 1].forEach((p) => gardees.add(p));
  }
  const numeros = [...gardees].filter((p) => p >= 1 && p <= nombreDePages).sort((a, b) => a - b);

  const resultat: (number | '…')[] = [];
  numeros.forEach((p, i) => {
    const precedent = numeros[i - 1];
    if (precedent !== undefined && p - precedent === 2) {
      resultat.push(precedent + 1);
    } else if (precedent !== undefined && p - precedent > 2) {
      resultat.push('…');
    }
    resultat.push(p);
  });
  return resultat;
}

/** « 1 à 15 sur 127 ». Sans ligne : « Aucun apprenant », ou le texte donné. */
export function plageAffichee(page: number, taille: number, total: number, vide = 'Aucun apprenant'): string {
  if (total === 0) {
    return vide;
  }
  const debut = (page - 1) * taille + 1;
  return `${debut} à ${Math.min(page * taille, total)} sur ${total}`;
}
