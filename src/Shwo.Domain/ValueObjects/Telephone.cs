namespace Shwo.Domain.ValueObjects;

/// <summary>
/// Numéro de téléphone, stocké au format international E.164 : « +237XXXXXXXXX » pour le Cameroun,
/// « +33612345678 » pour un numéro étranger.
/// </summary>
/// <remarks>
/// La plupart des apprenants ont un numéro camerounais : il est vérifié strictement (9 chiffres, 6 ou 2).
/// Un numéro étranger (Nigeria, Tchad, France…) est seulement vérifié au format international :
/// de 8 à 15 chiffres, indicatif compris. Les règles de chaque pays demanderaient une bibliothèque dédiée.
/// </remarks>
public sealed record Telephone
{
    private const string IndicatifCameroun = "237";
    private const int LongueurNumeroNational = 9;
    private const int LongueurInternationaleMin = 8;
    private const int LongueurInternationaleMax = 15;

    public string Valeur { get; }

    private Telephone(string valeur)
    {
        Valeur = valeur;
    }

    /// <summary>
    /// Accepte « 677 12 34 56 », « 677-12-34-56 », « 237677123456 » ou « +237 677 12 34 56 » pour le Cameroun,
    /// et « +33 6 12 34 56 78 » ou « 0033 6 12 34 56 78 » pour un numéro étranger.
    /// </summary>
    public static Telephone Creer(string? saisie)
    {
        if (string.IsNullOrWhiteSpace(saisie))
        {
            throw new ArgumentException("Le numéro de téléphone est obligatoire.", nameof(saisie));
        }

        string chiffres = new(saisie.Where(c => !char.IsWhiteSpace(c) && c is not '-' and not '.' and not '(' and not ')').ToArray());

        // « 00 » est la façon d'écrire « + » au clavier d'un téléphone fixe.
        bool international = chiffres.StartsWith('+') || chiffres.StartsWith("00", StringComparison.Ordinal);
        if (international)
        {
            chiffres = chiffres.StartsWith('+') ? chiffres[1..] : chiffres[2..];
        }

        if (international && !chiffres.StartsWith(IndicatifCameroun, StringComparison.Ordinal))
        {
            return Etranger(chiffres, nameof(saisie));
        }

        if (chiffres.Length == IndicatifCameroun.Length + LongueurNumeroNational
            && chiffres.StartsWith(IndicatifCameroun, StringComparison.Ordinal))
        {
            chiffres = chiffres[IndicatifCameroun.Length..];
        }
        else if (international)
        {
            // « +237 » suivi d'un numéro de mauvaise longueur.
            chiffres = chiffres[IndicatifCameroun.Length..];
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

        return new Telephone($"+{IndicatifCameroun}{chiffres}");
    }

    private static Telephone Etranger(string chiffres, string nomParametre)
    {
        bool estValide = chiffres.Length is >= LongueurInternationaleMin and <= LongueurInternationaleMax
            && chiffres.All(char.IsAsciiDigit)
            && chiffres[0] != '0';

        if (!estValide)
        {
            throw new ArgumentException(
                "Le numéro international doit compter de 8 à 15 chiffres, indicatif du pays compris.",
                nomParametre);
        }

        return new Telephone($"+{chiffres}");
    }

    public override string ToString() => Valeur;
}
