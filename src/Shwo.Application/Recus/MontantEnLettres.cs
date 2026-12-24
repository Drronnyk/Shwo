namespace Shwo.Application.Recus;

/// <summary>« soixante-deux mille cinq cents francs CFA » : le montant en toutes lettres, comme l'exige une facture.</summary>
public static class MontantEnLettres
{
    private static readonly string[] JusquaSeize =
    [
        "zéro", "un", "deux", "trois", "quatre", "cinq", "six", "sept", "huit", "neuf",
        "dix", "onze", "douze", "treize", "quatorze", "quinze", "seize",
    ];

    private static readonly string[] Dizaines = ["", "dix", "vingt", "trente", "quarante", "cinquante", "soixante"];

    /// <param name="montant">Un montant en FCFA, sans centimes.</param>
    public static string Francs(decimal montant)
    {
        long n = decimal.ToInt64(montant);
        ArgumentOutOfRangeException.ThrowIfNegative(n, nameof(montant));

        // « un million de francs », mais « un million cinq cent mille francs ».
        string liaison = n >= 1_000_000 && n % 1_000_000 == 0 ? "de " : string.Empty;
        return $"{Nombre(n)} {liaison}{(n < 2 ? "franc" : "francs")} CFA";
    }

    private static string Nombre(long n)
    {
        if (n == 0)
        {
            return JusquaSeize[0];
        }

        List<string> mots = [];
        Grouper(mots, ref n, 1_000_000_000, "milliard");
        Grouper(mots, ref n, 1_000_000, "million");

        if (n >= 1000)
        {
            // « mille » est invariable, ne se dit pas « un mille », et retire le s : « quatre-vingt mille ».
            long milliers = n / 1000;
            mots.Add(milliers == 1 ? "mille" : $"{Centaines((int)milliers, finale: false)} mille");
            n %= 1000;
        }

        if (n > 0)
        {
            mots.Add(Centaines((int)n, finale: true));
        }

        return string.Join(' ', mots);
    }

    /// <summary>« million » et « milliard » sont des noms : ils prennent un s, et laissent le leur à « cents » et « vingts ».</summary>
    private static void Grouper(List<string> mots, ref long n, long unite, string nom)
    {
        long combien = n / unite;
        if (combien > 0)
        {
            mots.Add($"{(combien < 1000 ? Centaines((int)combien, finale: true) : Nombre(combien))} {nom}{(combien > 1 ? "s" : string.Empty)}");
            n %= unite;
        }
    }

    /// <param name="finale">Vrai si rien ne suit : « deux cents », « quatre-vingts », mais « deux cent mille ».</param>
    private static string Centaines(int n, bool finale)
    {
        int centaines = n / 100;
        int reste = n % 100;
        string debut = centaines switch
        {
            0 => string.Empty,
            1 => "cent",
            _ => $"{JusquaSeize[centaines]} cent{(reste == 0 && finale ? "s" : string.Empty)}",
        };
        return reste == 0 ? debut : $"{debut} {DeuxChiffres(reste, finale)}".TrimStart();
    }

    private static string DeuxChiffres(int n, bool finale)
    {
        if (n <= 16)
        {
            return JusquaSeize[n];
        }

        if (n >= 80)
        {
            return n == 80 ? (finale ? "quatre-vingts" : "quatre-vingt") : $"quatre-vingt-{DeuxChiffres(n - 80, finale)}";
        }

        // Soixante-dix se compte à partir de soixante : « soixante et onze », « soixante-douze ».
        int dizaine = n >= 70 ? 6 : n / 10;
        int reste = n - (dizaine * 10);
        return reste switch
        {
            0 => Dizaines[dizaine],
            1 or 11 => $"{Dizaines[dizaine]} et {JusquaSeize[reste]}",
            _ => $"{Dizaines[dizaine]}-{DeuxChiffres(reste, finale)}",
        };
    }
}
