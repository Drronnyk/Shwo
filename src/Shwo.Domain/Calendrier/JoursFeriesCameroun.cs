namespace Shwo.Domain.Calendrier;

/// <summary>
/// Les jours fériés du Cameroun dont la date se calcule : les fêtes à date fixe, et celles qui suivent Pâques.
/// </summary>
/// <remarks>
/// La fin du Ramadan et la fête du Mouton n'y sont pas : leur date dépend de l'observation de la lune et
/// n'est confirmée que quelques jours avant. Les ponts non plus : ils sont décidés par décret.
/// </remarks>
public static class JoursFeriesCameroun
{
    public const int PremiereAnnee = 2000;
    public const int DerniereAnnee = 2100;

    public static IReadOnlyList<(string Nom, DateOnly Date)> De(int annee)
    {
        if (annee is < PremiereAnnee or > DerniereAnnee)
        {
            throw new ArgumentException($"L'année doit être comprise entre {PremiereAnnee} et {DerniereAnnee}.", nameof(annee));
        }

        DateOnly paques = Paques(annee);
        return new (string Nom, DateOnly Date)[]
        {
            ("Jour de l'an", new(annee, 1, 1)),
            ("Fête de la jeunesse", new(annee, 2, 11)),
            ("Vendredi saint", paques.AddDays(-2)),
            ("Fête du travail", new(annee, 5, 1)),
            ("Ascension", paques.AddDays(39)),
            ("Fête nationale", new(annee, 5, 20)),
            ("Assomption", new(annee, 8, 15)),
            ("Noël", new(annee, 12, 25)),
        }.OrderBy(j => j.Date).ToList();
    }

    /// <summary>Le dimanche de Pâques du calendrier grégorien (algorithme de Meeus, Jones et Butcher).</summary>
    private static DateOnly Paques(int annee)
    {
        int a = annee % 19;
        int b = annee / 100;
        int c = annee % 100;
        int d = b / 4;
        int e = b % 4;
        int f = (b + 8) / 25;
        int g = (b - f + 1) / 3;
        int h = ((19 * a) + b - d - g + 15) % 30;
        int i = c / 4;
        int k = c % 4;
        int l = (32 + (2 * e) + (2 * i) - h - k) % 7;
        int m = (a + (11 * h) + (22 * l)) / 451;
        int n = h + l - (7 * m) + 114;
        return new DateOnly(annee, n / 31, (n % 31) + 1);
    }
}
