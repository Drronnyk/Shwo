namespace Shwo.Domain.ValueObjects;

/// <summary>
/// Numéro de téléphone camerounais, stocké au format international « +237XXXXXXXXX ».
/// </summary>
public sealed record Telephone
{
    private const string Indicatif = "237";
    private const int LongueurNumeroNational = 9;

    public string Valeur { get; }

    private Telephone(string valeur)
    {
        Valeur = valeur;
    }

    /// <summary>
    /// Accepte « 677 12 34 56 », « 677-12-34-56 », « 237677123456 » ou « +237 677 12 34 56 ».
    /// </summary>
    public static Telephone Creer(string? saisie)
    {
        if (string.IsNullOrWhiteSpace(saisie))
        {
            throw new ArgumentException("Le numéro de téléphone est obligatoire.", nameof(saisie));
        }

        string chiffres = new(saisie.Where(c => !char.IsWhiteSpace(c) && c is not '-' and not '.').ToArray());

        if (chiffres.StartsWith('+'))
        {
            chiffres = chiffres[1..];
        }

        if (chiffres.Length == Indicatif.Length + LongueurNumeroNational && chiffres.StartsWith(Indicatif, StringComparison.Ordinal))
        {
            chiffres = chiffres[Indicatif.Length..];
        }

        bool estValide = chiffres.Length == LongueurNumeroNational
            && chiffres.All(char.IsAsciiDigit)
            && chiffres[0] is '6' or '2';

        if (!estValide)
        {
            throw new ArgumentException(
                "Le numéro doit être un numéro camerounais de 9 chiffres commençant par 6 (mobile) ou 2 (fixe).",
                nameof(saisie));
        }

        return new Telephone($"+{Indicatif}{chiffres}");
    }

    public override string ToString() => Valeur;
}
