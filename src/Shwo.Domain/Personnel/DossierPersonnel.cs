using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Personnel;

/// <summary>
/// Ce que la fiche d'un membre dit en plus de son identité de base et de son poste.
/// Regroupé pour être vérifié et remplacé d'un seul coup (<see cref="MembrePersonnel.Completer"/>).
/// </summary>
public sealed record DossierPersonnel
{
    /// <summary>Obligatoire, comme le contrat : <see cref="MembrePersonnel.Completer"/> refuse un dossier sans l'un ou l'autre.</summary>
    public PieceIdentite? Piece { get; init; }

    public Contrat? Contrat { get; init; }

    public EtatCivil? EtatCivil { get; init; }

    /// <summary>Le dernier diplôme obtenu.</summary>
    public NiveauEtudes? NiveauEtudes { get; init; }

    public int? AnneesExperience { get; init; }

    /// <summary>Ignorées si le membre n'est pas enseignant, comme <see cref="JoursDisponibles"/>.</summary>
    public string? Certifications { get; init; }

    public IReadOnlyList<DayOfWeek> JoursDisponibles { get; init; } = [];

    public Paie? Paie { get; init; }

    public ContactUrgence? Urgence { get; init; }
}
