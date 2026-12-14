using System.Globalization;

namespace Shwo.Application.Common;

/// <summary>
/// La recherche d'une personne telle qu'on la tape au guichet : le nom sans se soucier des accents ni des majuscules
/// (« aicha » trouve « Aïcha »), dans un sens ou dans l'autre (« Mbarga Aïcha » ou « Aïcha Mbarga »),
/// ou un morceau du téléphone, espaces ignorés (« 677 98 »).
/// </summary>
public static class Recherche
{
    private static readonly CompareInfo Comparaison = CultureInfo.GetCultureInfo("fr-FR").CompareInfo;
    private const CompareOptions SansAccentNiCasse = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    /// <summary>L'ordre d'un annuaire français : « Éto » se range avec les E.</summary>
    public static readonly StringComparer OrdreAlphabetique =
        StringComparer.Create(CultureInfo.GetCultureInfo("fr-FR"), ignoreCase: true);

    /// <summary>Vrai si le texte est vide, ou s'il se retrouve dans le nom complet ou le téléphone.</summary>
    public static bool Correspond(string nom, string prenom, string telephone, string? texte) =>
        ParNom(nom, prenom, texte) || ParTelephone(telephone, texte);

    public static bool ParNom(string nom, string prenom, string? texte)
    {
        string cherche = texte?.Trim() ?? string.Empty;
        return cherche.Length == 0 || Contient($"{prenom} {nom}", cherche) || Contient($"{nom} {prenom}", cherche);
    }

    /// <summary>Au moins deux chiffres tapés : un seul chiffre se retrouverait dans presque tous les numéros.</summary>
    public static bool ParTelephone(string telephone, string? texte)
    {
        string chiffres = new((texte ?? string.Empty).Where(char.IsAsciiDigit).ToArray());
        return chiffres.Length >= 2 && telephone.Contains(chiffres, StringComparison.Ordinal);
    }

    public static bool Contient(string source, string cherche) =>
        Comparaison.IndexOf(source, cherche, SansAccentNiCasse) >= 0;
}
