using Shwo.Domain.Personnel;

namespace Shwo.Application.Personnel;

/// <summary>La fiche d'un membre du personnel, telle qu'elle sort de l'API.</summary>
/// <param name="SiteId">Null pour un directeur : il travaille sur tous les sites.</param>
/// <param name="ArriveLe">Le moment où la fiche a été enregistrée.</param>
public sealed record MembrePersonnelDto(
    Guid Id,
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    RolePersonnel Role,
    Guid? SiteId,
    IReadOnlyList<Guid> LanguesEnseignees,
    DateTimeOffset ArriveLe,
    bool Actif,
    DateTimeOffset? PhotoModifieeLe)
{
    public static MembrePersonnelDto Depuis(MembrePersonnel membre) => new(
        membre.Id,
        membre.Nom,
        membre.Prenom,
        membre.Telephone.Valeur,
        membre.Email,
        membre.Role,
        membre.SiteId,
        membre.LanguesEnseignees.ToList(),
        membre.ArriveLe,
        membre.Actif,
        membre.PhotoModifieeLe);
}
