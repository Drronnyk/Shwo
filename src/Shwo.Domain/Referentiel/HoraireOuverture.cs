namespace Shwo.Domain.Referentiel;

/// <summary>
/// L'ouverture d'un site un jour de la semaine : de telle heure à telle heure (« lundi, 8 h – 18 h »).
/// Un jour absent des horaires est un jour de fermeture.
/// </summary>
public sealed class HoraireOuverture
{
    public DayOfWeek Jour { get; private set; }

    public TimeOnly Ouverture { get; private set; }

    public TimeOnly Fermeture { get; private set; }

    private HoraireOuverture(DayOfWeek jour, TimeOnly ouverture, TimeOnly fermeture)
    {
        Jour = jour;
        Ouverture = ouverture;
        Fermeture = fermeture;
    }

    public static HoraireOuverture Creer(DayOfWeek jour, TimeOnly ouverture, TimeOnly fermeture)
    {
        if (!Enum.IsDefined(jour))
        {
            throw new ArgumentException("Le jour d'ouverture est inconnu.", nameof(jour));
        }

        if (fermeture <= ouverture)
        {
            throw new ArgumentException(
                $"Le {NomDuJour(jour)}, l'heure de fermeture doit suivre l'heure d'ouverture.", nameof(fermeture));
        }

        return new HoraireOuverture(jour, ouverture, fermeture);
    }

    /// <summary>Le rang dans la semaine française : lundi d'abord, dimanche en dernier.</summary>
    public int RangDansLaSemaine => ((int)Jour + 6) % 7;

    public static string NomDuJour(DayOfWeek jour) => jour switch
    {
        DayOfWeek.Monday => "lundi",
        DayOfWeek.Tuesday => "mardi",
        DayOfWeek.Wednesday => "mercredi",
        DayOfWeek.Thursday => "jeudi",
        DayOfWeek.Friday => "vendredi",
        DayOfWeek.Saturday => "samedi",
        _ => "dimanche",
    };
}
