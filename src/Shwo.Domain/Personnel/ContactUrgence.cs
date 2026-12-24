using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Personnel;

/// <summary>La personne à prévenir en cas d'urgence.</summary>
public sealed record ContactUrgence
{
    public const int LongueurMaxNom = 200;
    public const int LongueurMaxLien = 50;

    public string Nom { get; private init; }

    /// <summary>Conjoint, sœur, ami… en toutes lettres.</summary>
    public string? Lien { get; private init; }

    public Telephone Telephone { get; private init; }

    private ContactUrgence(string nom, string? lien, Telephone telephone)
    {
        Nom = nom;
        Lien = lien;
        Telephone = telephone;
    }

    public static ContactUrgence Creer(string? nom, string? lien, Telephone telephone)
    {
        ArgumentNullException.ThrowIfNull(telephone);

        return new ContactUrgence(
            Garde.TexteObligatoire(nom, "Le nom de la personne à prévenir", LongueurMaxNom, nameof(nom)),
            Garde.TexteFacultatif(lien, "Le lien avec la personne à prévenir", LongueurMaxLien, nameof(lien)),
            telephone);
    }
}
