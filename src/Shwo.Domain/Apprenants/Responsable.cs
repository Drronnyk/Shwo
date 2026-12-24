using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Apprenants;

/// <summary>Le lien entre l'apprenant et la personne à joindre.</summary>
public enum Filiation
{
    Pere = 1,
    Mere = 2,
    Tuteur = 3,
    GrandParent = 4,
    OncleOuTante = 5,
    FrereOuSoeur = 6,
    Conjoint = 7,
    Autre = 8,
}

/// <summary>Le parent ou tuteur de l'apprenant. S'il est renseigné, il l'est en entier : sans numéro, il ne sert à rien.</summary>
public sealed record Responsable
{
    public const int LongueurMaxNom = 150;

    public string Nom { get; private init; }

    public Filiation Filiation { get; private init; }

    public Telephone Telephone { get; private init; }

    private Responsable(string nom, Filiation filiation, Telephone telephone)
    {
        Nom = nom;
        Filiation = filiation;
        Telephone = telephone;
    }

    public static Responsable Creer(string? nom, Filiation filiation, Telephone telephone)
    {
        ArgumentNullException.ThrowIfNull(telephone);

        if (!Enum.IsDefined(filiation))
        {
            throw new ArgumentException("La filiation du parent ou tuteur est obligatoire.", nameof(filiation));
        }

        return new Responsable(
            Garde.TexteObligatoire(nom, "Le nom du parent ou tuteur", LongueurMaxNom, nameof(nom)), filiation, telephone);
    }
}
