using System.Net.Mail;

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

    /// <summary>Un texte qu'on peut laisser vide : une saisie vide vaut null.</summary>
    public static string? TexteFacultatif(string? valeur, string libelle, int longueurMax, string nomParametre) =>
        string.IsNullOrWhiteSpace(valeur) ? null : TexteObligatoire(valeur, libelle, longueurMax, nomParametre);

    /// <summary>
    /// Un e-mail facultatif, rendu en minuscules. Beaucoup de personnes n'utilisent que leur téléphone :
    /// une saisie vide vaut « pas d'e-mail ».
    /// </summary>
    public static string? EmailFacultatif(string? email, int longueurMax, string nomParametre)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        string texte = email.Trim().ToLowerInvariant();

        bool estValide = texte.Length <= longueurMax
            && MailAddress.TryCreate(texte, out MailAddress? adresse)
            && adresse.Address == texte
            && adresse.Host.Contains('.');

        if (!estValide)
        {
            throw new ArgumentException("L'adresse email n'est pas valide.", nomParametre);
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
