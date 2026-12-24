using Shwo.Domain.Common;
using Shwo.Domain.Sessions;

namespace Shwo.Domain.Calendrier;

/// <summary>
/// Un jour où le centre ne donne pas cours, ou plusieurs qui se suivent : un jour férié, des congés.
/// </summary>
/// <remarks>
/// C'est une information : elle s'affiche sur les sessions touchées, mais ne déplace ni leur fin ni ce qui est dû.
/// </remarks>
public sealed class JourFerme : Entite
{
    public const int LongueurMaxNom = 80;

    /// <summary>Un an : au-delà, c'est sûrement une faute de frappe dans l'année.</summary>
    public const int MaxJours = 366;

    public string Nom { get; private set; }

    public DateOnly Debut { get; private set; }

    /// <summary>Le dernier jour fermé, compris. Le même que le début pour un seul jour.</summary>
    public DateOnly Fin { get; private set; }

    private JourFerme(string nom, DateOnly debut, DateOnly fin)
    {
        Nom = nom;
        Debut = debut;
        Fin = fin;
    }

    public static JourFerme Creer(string nom, DateOnly debut, DateOnly fin) => new(Verifier(nom, debut, fin), debut, fin);

    public void Modifier(string nom, DateOnly debut, DateOnly fin)
    {
        Nom = Verifier(nom, debut, fin);
        Debut = debut;
        Fin = fin;
    }

    public bool Couvre(DateOnly jour) => Debut <= jour && jour <= Fin;

    /// <summary>
    /// Vrai si au moins un cours de la session tombe pendant la fermeture. Tant que ses jours de la semaine
    /// ne sont pas choisis, tous comptent. Le jour de la fin, la session est déjà terminée.
    /// </summary>
    public bool Touche(Session session)
    {
        ArgumentNullException.ThrowIfNull(session);

        DateOnly premier = Debut > session.DateDebut ? Debut : session.DateDebut;
        for (DateOnly jour = premier; jour <= Fin && jour < session.DateFin; jour = jour.AddDays(1))
        {
            if (session.Jours.Count == 0 || session.Jours.Contains(jour.DayOfWeek))
            {
                return true;
            }
        }

        return false;
    }

    private static string Verifier(string nom, DateOnly debut, DateOnly fin)
    {
        string nomValide = Garde.TexteObligatoire(nom, "Le nom du jour fermé", LongueurMaxNom, nameof(nom));
        if (debut == default)
        {
            throw new ArgumentException("La date du jour fermé est obligatoire.", nameof(debut));
        }

        if (fin < debut)
        {
            throw new ArgumentException("La fermeture ne peut pas finir avant d'avoir commencé.", nameof(fin));
        }

        if (fin.DayNumber - debut.DayNumber >= MaxJours)
        {
            throw new ArgumentException("Une fermeture ne peut pas durer plus d'un an.", nameof(fin));
        }

        return nomValide;
    }
}
