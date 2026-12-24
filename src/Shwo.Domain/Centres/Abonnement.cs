using Shwo.Domain.Common;

namespace Shwo.Domain.Centres;

public enum EtatAbonnement
{
    /// <summary>La date de début n'est pas encore là.</summary>
    AVenir = 1,

    EnCours = 2,

    /// <summary>Il reste sept jours ou moins : on prévient le directeur.</summary>
    BientotFini = 3,

    /// <summary>L'échéance est arrivée : le centre n'a plus accès à Shwo jusqu'au renouvellement.</summary>
    Termine = 4,
}

/// <summary>
/// L'abonnement d'un centre à Shwo : un forfait, une date de début et une échéance.
/// Un objet valeur : renouveler ou changer de forfait, c'est le remplacer en entier.
/// </summary>
/// <remarks>
/// Rien n'est enregistré à l'échéance : l'état se lit dans les dates, il est donc juste même si l'API dormait à minuit.
/// </remarks>
public sealed record Abonnement
{
    /// <summary>Combien de jours avant l'échéance le directeur est prévenu, du premier rappel au dernier.</summary>
    public static readonly IReadOnlyList<int> JoursDesRappels = [7, 3, 1];

    public static int JoursAvantPremierRappel => JoursDesRappels[0];

    public Guid ForfaitId { get; private init; }

    public DateOnly Debut { get; private init; }

    /// <summary>L'échéance : l'accès se ferme ce jour-là, dès le matin. C'est aussi le premier jour de la période suivante.</summary>
    public DateOnly Fin { get; private init; }

    private Abonnement(Guid forfaitId, DateOnly debut, DateOnly fin)
    {
        ForfaitId = forfaitId;
        Debut = debut;
        Fin = fin;
    }

    public static Abonnement Creer(Guid forfaitId, DateOnly debut, DateOnly fin)
    {
        Garde.IdObligatoire(forfaitId, "Le forfait", nameof(forfaitId));

        // Une date absente de la requête arrive ici comme le 1er janvier de l'an 1.
        if (debut == default)
        {
            throw new ArgumentException("La date de début est obligatoire.", nameof(debut));
        }

        if (fin <= debut)
        {
            throw new ArgumentException("La date de fin doit venir après la date de début.", nameof(fin));
        }

        return new Abonnement(forfaitId, debut, fin);
    }

    /// <summary>
    /// Un mois de plus dans le même forfait, une fois la facture réglée. Payé à temps, il s'enchaîne à l'échéance. Payé en
    /// retard, il part du jour du paiement : le centre était bloqué, il ne paie pas ces jours-là.
    /// </summary>
    public Abonnement Renouveler(DateOnly paiement)
    {
        DateOnly debut = paiement > Fin ? paiement : Fin;
        return new Abonnement(ForfaitId, debut, debut.AddMonths(1));
    }

    /// <summary>Zéro le jour de l'échéance, négatif ensuite.</summary>
    public int JoursRestantsLe(DateOnly jour) => Fin.DayNumber - jour.DayNumber;

    public EtatAbonnement EtatLe(DateOnly jour) =>
        jour < Debut ? EtatAbonnement.AVenir
        : jour >= Fin ? EtatAbonnement.Termine
        : JoursRestantsLe(jour) <= JoursAvantPremierRappel ? EtatAbonnement.BientotFini
        : EtatAbonnement.EnCours;
}
