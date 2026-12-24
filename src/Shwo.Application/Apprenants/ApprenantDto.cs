using Shwo.Domain.Apprenants;

namespace Shwo.Application.Apprenants;

/// <summary>
/// Ce que l'on renvoie à l'extérieur. On n'expose jamais l'entité elle-même :
/// le domaine peut évoluer sans casser l'API, et on choisit précisément ce qui sort.
/// </summary>
public sealed record ApprenantDto(
    Guid Id,
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    LangueInterface LangueInterface,
    Guid SiteId,
    DateTimeOffset? PhotoModifieeLe)
{
    public static ApprenantDto Depuis(Apprenant apprenant) => new(
        apprenant.Id,
        apprenant.Nom,
        apprenant.Prenom,
        apprenant.Telephone.Valeur,
        apprenant.Email,
        apprenant.LangueInterface,
        apprenant.SiteId,
        apprenant.PhotoModifieeLe);
}
