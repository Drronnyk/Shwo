using Shwo.Domain.Common;

namespace Shwo.Domain.ValueObjects;

/// <summary>
/// Qui est la personne et où elle vit. Rien n'est obligatoire ici :
/// chaque fiche décide de ce qu'elle exige (l'apprenant, sa date de naissance).
/// </summary>
public sealed record EtatCivil
{
    public const int LongueurMaxTexte = 100;
    public const int AgeMajorite = 18;
    private const int AgeMax = 120;

    public DateOnly? DateNaissance { get; private init; }

    public string? LieuNaissance { get; private init; }

    public Sexe? Sexe { get; private init; }

    /// <summary>Le code ISO du pays, sur deux lettres : « CM ».</summary>
    public string? Nationalite { get; private init; }

    public string? Ville { get; private init; }

    public string? Quartier { get; private init; }

    private EtatCivil(DateOnly? dateNaissance, string? lieuNaissance, Sexe? sexe, string? nationalite, string? ville, string? quartier)
    {
        DateNaissance = dateNaissance;
        LieuNaissance = lieuNaissance;
        Sexe = sexe;
        Nationalite = nationalite;
        Ville = ville;
        Quartier = quartier;
    }

    public static EtatCivil Creer(
        DateOnly? dateNaissance,
        string? lieuNaissance,
        Sexe? sexe,
        string? nationalite,
        string? ville,
        string? quartier,
        DateOnly aujourdHui)
    {
        if (dateNaissance >= aujourdHui || dateNaissance < aujourdHui.AddYears(-AgeMax))
        {
            throw new ArgumentException("La date de naissance n'est pas valide.", nameof(dateNaissance));
        }

        if (sexe is Sexe s && !Enum.IsDefined(s))
        {
            throw new ArgumentException("Le sexe est inconnu.", nameof(sexe));
        }

        string? pays = string.IsNullOrWhiteSpace(nationalite) ? null : nationalite.Trim().ToUpperInvariant();
        if (pays is not null && !(pays.Length == 2 && pays.All(char.IsAsciiLetterUpper)))
        {
            throw new ArgumentException("La nationalité n'est pas valide.", nameof(nationalite));
        }

        return new EtatCivil(
            dateNaissance,
            Garde.TexteFacultatif(lieuNaissance, "Le lieu de naissance", LongueurMaxTexte, nameof(lieuNaissance)),
            sexe,
            pays,
            Garde.TexteFacultatif(ville, "La ville", LongueurMaxTexte, nameof(ville)),
            Garde.TexteFacultatif(quartier, "Le quartier", LongueurMaxTexte, nameof(quartier)));
    }

    /// <summary>Majeur le jour de ses 18 ans. Sans date de naissance, on ne peut pas dire : faux.</summary>
    public bool EstMineur(DateOnly aujourdHui) => DateNaissance?.AddYears(AgeMajorite) > aujourdHui;
}
