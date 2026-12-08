using Shwo.Domain.Common;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Une langue enseignée par le centre, identifiée par son code ISO 639-1 (ex. « en »).
/// </summary>
public sealed class Langue : Entite
{
    public const int LongueurMaxNom = 50;

    public string Nom { get; private set; }

    public string Code { get; private set; }

    private Langue(string nom, string code)
    {
        Nom = nom;
        Code = code;
    }

    public static Langue Creer(string nom, string code)
    {
        return new Langue(
            Garde.TexteObligatoire(nom, "Le nom de la langue", LongueurMaxNom, nameof(nom)),
            NormaliserCode(code));
    }

    private static string NormaliserCode(string? code)
    {
        string texte = code?.Trim() ?? string.Empty;

        if (texte.Length != 2 || !texte.All(char.IsAsciiLetter))
        {
            throw new ArgumentException(
                "Le code de la langue doit contenir exactement 2 lettres (code ISO 639-1, ex. « en »).",
                nameof(code));
        }

        return texte.ToLowerInvariant();
    }
}
