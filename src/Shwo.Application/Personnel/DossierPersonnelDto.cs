using Shwo.Application.Common;
using Shwo.Domain.Personnel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Personnel;

public sealed record ContratDto(TypeContrat Type, DateOnly? Debut, DateOnly? Fin);

/// <param name="Remuneration">En FCFA : par mois ou par heure, selon <paramref name="Mode"/>.</param>
public sealed record PaieDto(
    ModeRemuneration? Mode, decimal? Remuneration, string? NumeroCnps, string? MobileMoney, string? CompteBancaire)
{
    /// <summary>Sans les valeurs : le texte d'un record les écrirait sinon dans les journaux techniques.</summary>
    public override string ToString() => nameof(PaieDto);
}

public sealed record ContactUrgenceDto(string Nom, string? Lien, string Telephone);

/// <summary>
/// Le reste de la fiche d'un membre, dans le même format à la lecture et à l'enregistrement.
/// Il contient la paie : il ne sort que par les routes réservées au directeur.
/// </summary>
/// <param name="Piece">Obligatoire à l'enregistrement, comme <paramref name="Contrat"/>. Null à la lecture d'une fiche ancienne, pas encore complétée.</param>
/// <param name="Certifications">Pour un enseignant seulement, comme <paramref name="JoursDisponibles"/>.</param>
public sealed record DossierPersonnelDto(
    PieceIdentiteDto? Piece,
    ContratDto? Contrat,
    EtatCivilDto? EtatCivil = null,
    NiveauEtudes? NiveauEtudes = null,
    int? AnneesExperience = null,
    string? Certifications = null,
    IReadOnlyList<DayOfWeek>? JoursDisponibles = null,
    PaieDto? Paie = null,
    ContactUrgenceDto? Urgence = null)
{
    public static DossierPersonnelDto Depuis(MembrePersonnel membre) => new(
        membre.Piece is null ? null : PieceIdentiteDto.Depuis(membre.Piece),
        membre.Contrat is { } c ? new ContratDto(c.Type, c.Debut, c.Fin) : null,
        membre.EtatCivil is null ? null : EtatCivilDto.Depuis(membre.EtatCivil),
        membre.NiveauEtudes,
        membre.AnneesExperience,
        membre.Certifications,
        membre.JoursDisponibles.ToList(),
        membre.Paie is { } p
            ? new PaieDto(p.Mode, p.Remuneration?.Valeur, p.NumeroCnps, p.MobileMoney?.Valeur, p.CompteBancaire)
            : null,
        membre.Urgence is { } u ? new ContactUrgenceDto(u.Nom, u.Lien, u.Telephone.Valeur) : null);

    /// <summary>Un dossier absent vaut un dossier vide : le domaine dit ce qui manque.</summary>
    internal static DossierPersonnel Verifier(DossierPersonnelDto? dossier, DateOnly aujourdHui) =>
        (dossier ?? new DossierPersonnelDto(Piece: null, Contrat: null)).VersDomaine(aujourdHui);

    /// <summary>Chaque partie est vérifiée par le domaine : une saisie invalide lance une ArgumentException.</summary>
    private DossierPersonnel VersDomaine(DateOnly aujourdHui) => new()
    {
        Piece = Piece?.VersDomaine(),
        Contrat = Contrat is { } c ? Domain.Personnel.Contrat.Creer(c.Type, c.Debut, c.Fin) : null,
        EtatCivil = EtatCivil?.VersDomaine(aujourdHui),
        NiveauEtudes = NiveauEtudes,
        AnneesExperience = AnneesExperience,
        Certifications = Certifications,
        JoursDisponibles = JoursDisponibles ?? [],
        Paie = Paie is { } p
            ? Domain.Personnel.Paie.Creer(
                p.Mode,
                p.Remuneration is decimal montant ? Montant.Creer(montant) : null,
                p.NumeroCnps,
                string.IsNullOrWhiteSpace(p.MobileMoney) ? null : Telephone.Creer(p.MobileMoney),
                p.CompteBancaire)
            : null,
        Urgence = Urgence is { } u ? ContactUrgence.Creer(u.Nom, u.Lien, Telephone.Creer(u.Telephone)) : null,
    };
}
