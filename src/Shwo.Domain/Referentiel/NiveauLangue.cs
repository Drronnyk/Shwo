using Shwo.Domain.Common;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Un niveau proposé par une langue, avec sa durée en semaines (ex. A1 en 12 semaines)
/// et ce qu'on y apprend, dans les mots du centre.
/// Il appartient à la langue : il n'existe pas sans elle.
/// </summary>
public sealed class NiveauLangue
{
    /// <summary>Deux ans : au-delà, c'est sûrement une faute de frappe.</summary>
    public const int MaxSemaines = 104;

    public const int LongueurMaxDescription = 200;

    private readonly List<Guid> _livresCompris = [];

    public Niveau Niveau { get; private set; }

    public int DureeSemaines { get; private set; }

    /// <summary>Facultative : ce que l'apprenant sait faire à la fin du niveau.</summary>
    public string? Description { get; private set; }

    /// <summary>Les documents donnés à chaque inscrit sans supplément. Vide : les livres se vendent à part.</summary>
    public IReadOnlyList<Guid> LivresCompris => _livresCompris.AsReadOnly();

    private NiveauLangue(Niveau niveau, int dureeSemaines, string? description)
    {
        Description = description;
        Niveau = niveau;
        DureeSemaines = dureeSemaines;
    }

    internal static NiveauLangue Creer(Niveau niveau, int dureeSemaines, string? description, IEnumerable<Guid>? livresCompris = null)
    {
        if (!Enum.IsDefined(niveau))
        {
            throw new ArgumentException("Le niveau est inconnu.", nameof(niveau));
        }

        if (dureeSemaines < 1 || dureeSemaines > MaxSemaines)
        {
            throw new ArgumentException(
                $"La durée du niveau {niveau} doit être comprise entre 1 et {MaxSemaines} semaines.", nameof(dureeSemaines));
        }

        string? descriptionValide = string.IsNullOrWhiteSpace(description)
            ? null
            : Garde.TexteObligatoire(description, $"La description du niveau {niveau}", LongueurMaxDescription, nameof(description));

        NiveauLangue cree = new(niveau, dureeSemaines, descriptionValide);
        foreach (Guid documentId in (livresCompris ?? []).Distinct())
        {
            Garde.IdObligatoire(documentId, "Le livre compris", nameof(livresCompris));
            cree._livresCompris.Add(documentId);
        }

        return cree;
    }
}
