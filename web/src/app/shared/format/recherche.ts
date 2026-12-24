/** « Aïcha » → « aicha » : sans accents ni majuscules, comme on tape au guichet. */
export const simplifier = (texte: string): string =>
  texte.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase();

/**
 * La même règle que la recherche du serveur : le nom dans un sens ou dans l'autre, sans accents ni majuscules,
 * ou au moins deux chiffres d'un téléphone (espaces ignorés).
 */
export const Recherche = {
  correspond(nom: string, prenom: string, telephone: string, texte: string): boolean {
    const cherche = simplifier(texte.trim());
    if (!cherche) {
      return true;
    }
    const chiffres = texte.replace(/\D/g, '');
    return (
      simplifier(`${prenom} ${nom}`).includes(cherche) ||
      simplifier(`${nom} ${prenom}`).includes(cherche) ||
      (chiffres.length >= 2 && telephone.includes(chiffres))
    );
  },
};
