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
    DateTimeOffset? PhotoModifieeLe,
    ProfilApprenantDto Profil,
    bool EstClient = false,
    bool EstArchive = false)
{
    /// <param name="avecPiece">
    /// Vrai pour le secrétariat et l'apprenant lui-même. Le numéro de la pièce est une donnée sensible :
    /// ni la recherche ni l'enseignant n'en ont besoin.
    /// </param>
    public static ApprenantDto Depuis(Apprenant apprenant, bool avecPiece = false) => new(
        apprenant.Id,
        apprenant.Nom,
        apprenant.Prenom,
        apprenant.Telephone.Valeur,
        apprenant.Email,
        apprenant.LangueInterface,
        apprenant.SiteId,
        apprenant.PhotoModifieeLe,
        ProfilApprenantDto.Depuis(apprenant, avecPiece),
        apprenant.EstClient,
        apprenant.EstArchive);
}
