using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Personnel;

public sealed record NiveauxLangueDto(Guid LangueId, IReadOnlyList<Niveau> Niveaux);

/// <summary>La fiche d'un membre du personnel, telle qu'elle sort de l'API.</summary>
/// <param name="SiteId">Null pour un directeur : il travaille sur tous les sites.</param>
/// <param name="NiveauxEnseignes">Les niveaux précisés, langue par langue. Une langue absente : tous ses niveaux.</param>
/// <param name="ArriveLe">Le moment où la fiche a été enregistrée.</param>
/// <param name="Dossier">Le contrat, la paie… Seulement quand on ouvre la fiche : null dans les listes.</param>
public sealed record MembrePersonnelDto(
    Guid Id,
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    RolePersonnel Role,
    Guid? SiteId,
    IReadOnlyList<Guid> LanguesEnseignees,
    IReadOnlyList<NiveauxLangueDto> NiveauxEnseignes,
    DateTimeOffset ArriveLe,
    bool Actif,
    DateTimeOffset? PhotoModifieeLe,
    DossierPersonnelDto? Dossier = null)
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
        membre.LanguesEnseignees
            .Select(l => new NiveauxLangueDto(l, membre.NiveauxPour(l)))
            .Where(l => l.Niveaux.Count > 0)
            .ToList(),
        membre.ArriveLe,
        membre.Actif,
        membre.PhotoModifieeLe);
}
