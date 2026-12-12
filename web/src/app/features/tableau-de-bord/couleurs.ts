/** Les six teintes validées pour les daltonismes, définies dans la feuille de style du tableau de bord (clair et sombre). */
const NOMBRE_DE_TEINTES = 6;

/**
 * La couleur de chaque langue affichée dans un graphique.
 * Chaque langue a sa couleur, choisie à sa création : on la garde, c'est la même partout dans Shwo.
 * Mais si deux langues affichées ont la même couleur (le violet proposé par défaut, par exemple),
 * l'anneau devient illisible : on passe alors à la palette validée, attribuée dans l'ordre du référentiel
 * (jamais selon le classement, pour qu'une langue ne change pas de couleur quand elle gagne une place).
 */
export function couleursDesLangues(
  affichees: readonly string[],
  referentiel: readonly { id: string; couleur: string }[],
): Map<string, string> {
  const propres = affichees.map((id) => referentiel.find((l) => l.id === id)?.couleur.toLowerCase() ?? '');
  const distinctes = propres.every((c) => c !== '') && new Set(propres).size === propres.length;
  if (distinctes) {
    return new Map(affichees.map((id, i) => [id, propres[i]]));
  }
  const ordre = [...affichees].sort(
    (a, b) => referentiel.findIndex((l) => l.id === a) - referentiel.findIndex((l) => l.id === b),
  );
  return new Map(ordre.map((id, i) => [id, `var(--serie-${(i % NOMBRE_DE_TEINTES) + 1})`]));
}
