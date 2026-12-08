namespace Shwo.Domain.Common;

/// <summary>
/// Vérifications communes aux entités. Chaque méthode lance une ArgumentException
/// avec un message en français si la règle n'est pas respectée.
/// </summary>
internal static class Garde
{
    public static string TexteObligatoire(string? valeur, string libelle, int longueurMax, string nomParametre)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            throw new ArgumentException($"{libelle} est obligatoire.", nomParametre);
        }

        string texte = valeur.Trim();

        if (texte.Length > longueurMax)
        {
            throw new ArgumentException($"{libelle} ne peut pas dépasser {longueurMax} caractères.", nomParametre);
        }

        return texte;
    }

    public static Guid IdObligatoire(Guid id, string libelle, string nomParametre)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException($"{libelle} est obligatoire.", nomParametre);
        }

        return id;
    }
}
