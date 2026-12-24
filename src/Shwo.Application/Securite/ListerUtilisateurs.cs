using Shwo.Application.Abstractions;
using Shwo.Application.Personnel;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Securite;

/// <summary>Une ligne de « Paramètres › Utilisateurs et accès » : le compte, et la personne à qui il appartient.</summary>
/// <param name="MembreId">Sa fiche du personnel. Null pour un apprenant, ou un compte créé sans fiche.</param>
/// <param name="Nom">Le nom de la fiche. Null pour un compte sans fiche : il ne reste que l'e-mail.</param>
public sealed record UtilisateurDto(
    Guid Id,
    string Email,
    string Role,
    Guid? SiteId,
    bool Actif,
    StatutCompteMembre Statut,
    Guid? MembreId,
    Guid? ApprenantId,
    string? Nom,
    string? Prenom,
    DateTimeOffset? PhotoModifieeLe);

/// <summary>Le directeur voit tous les comptes de son centre, personnel et apprenants, par e-mail.</summary>
public sealed class ListerUtilisateurs(
    IServiceIdentite identite, IMembrePersonnelDepot membres, IApprenantDepot apprenants, TimeProvider horloge)
{
    public async Task<IReadOnlyList<UtilisateurDto>> ExecuterAsync(CancellationToken ct = default)
    {
        IReadOnlyList<CompteDto> comptes = await identite.ListerAsync(ct);
        IReadOnlyList<MembrePersonnel> personnel = await membres.ListerParSiteAsync(null, ct);
        List<Guid> apprenantIds = comptes.Where(c => c.ApprenantId is not null).Select(c => c.ApprenantId!.Value).ToList();
        Dictionary<Guid, Apprenant> parApprenant = (await apprenants.ListerParIdsAsync(apprenantIds, ct)).ToDictionary(a => a.Id);

        DateTimeOffset maintenant = horloge.GetUtcNow();
        return comptes.Select(compte =>
        {
            MembrePersonnel? membre = FicheDuCompte(compte, comptes, personnel);
            Apprenant? apprenant = compte.ApprenantId is Guid id ? parApprenant.GetValueOrDefault(id) : null;

            return new UtilisateurDto(
                compte.Id,
                compte.Email,
                compte.Role,
                compte.SiteId,
                compte.Actif,
                CompteMembreDto.StatutDuCompte(compte.Actif, compte.MotDePasseDefini, compte.InvitationExpireLe, maintenant),
                membre?.Id,
                compte.ApprenantId,
                membre?.Nom ?? apprenant?.Nom,
                membre?.Prenom ?? apprenant?.Prenom,
                membre?.PhotoModifieeLe ?? apprenant?.PhotoModifieeLe);
        }).ToList();
    }

    /// <summary>
    /// La fiche liée au compte ; sinon, pour un compte créé avant ce lien, la fiche à la même adresse.
    /// La même règle que <see cref="IServiceIdentite.TrouverCompteDuMembreAsync"/>, vue depuis le compte.
    /// </summary>
    private static MembrePersonnel? FicheDuCompte(
        CompteDto compte, IReadOnlyList<CompteDto> comptes, IReadOnlyList<MembrePersonnel> personnel)
    {
        if (compte.MembrePersonnelId is Guid membreId)
        {
            return personnel.FirstOrDefault(m => m.Id == membreId);
        }

        return compte.ApprenantId is not null
            ? null
            : personnel.FirstOrDefault(m =>
                string.Equals(m.Email, compte.Email, StringComparison.OrdinalIgnoreCase)
                && comptes.All(c => c.MembrePersonnelId != m.Id));
    }
}
