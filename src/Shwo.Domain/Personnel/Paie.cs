using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Personnel;

public enum ModeRemuneration
{
    Mensuel = 1,
    Horaire = 2,
}

/// <summary>La rémunération d'un membre et où la verser. À ne montrer qu'au directeur.</summary>
public sealed record Paie
{
    public const int LongueurMaxNumeroCnps = 30;
    public const int LongueurMaxCompteBancaire = 40;

    /// <summary>Null quand le montant n'est pas renseigné.</summary>
    public ModeRemuneration? Mode { get; private init; }

    /// <summary>Le salaire du mois ou le taux d'une heure, selon <see cref="Mode"/>.</summary>
    public Montant? Remuneration { get; private init; }

    public string? NumeroCnps { get; private init; }

    public Telephone? MobileMoney { get; private init; }

    public string? CompteBancaire { get; private init; }

    private Paie()
    {
    }

    /// <summary>Null si rien n'est renseigné : une paie vide n'existe pas.</summary>
    public static Paie? Creer(
        ModeRemuneration? mode, Montant? remuneration, string? numeroCnps, Telephone? mobileMoney, string? compteBancaire)
    {
        if (remuneration is not null && (mode is null || !Enum.IsDefined(mode.Value)))
        {
            throw new ArgumentException("Précisez si la rémunération est au mois ou à l'heure.", nameof(mode));
        }

        string? cnps = Garde.TexteFacultatif(numeroCnps, "Le numéro CNPS", LongueurMaxNumeroCnps, nameof(numeroCnps));
        string? compte = Garde.TexteFacultatif(compteBancaire, "Le compte bancaire", LongueurMaxCompteBancaire, nameof(compteBancaire));

        return remuneration is null && cnps is null && mobileMoney is null && compte is null
            ? null
            : new Paie
            {
                Mode = remuneration is null ? null : mode,
                Remuneration = remuneration,
                NumeroCnps = cnps,
                MobileMoney = mobileMoney,
                CompteBancaire = compte,
            };
    }

    /// <summary>Sans les valeurs : le texte d'un record les écrirait sinon dans les journaux techniques.</summary>
    public override string ToString() => nameof(Paie);
}
