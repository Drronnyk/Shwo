using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Personnel;

/// <summary>
/// Ce que le domaine ne peut pas vérifier seul : le site et les langues choisis existent-ils ?
/// Le domaine, lui, vérifie que le poste les exige (un site pour une secrétaire, une langue pour un enseignant).
/// </summary>
internal static class VerificationPoste
{
    public static async Task<Erreur?> SiteInconnuAsync(RolePersonnel role, Guid? siteId, ISiteDepot sites, CancellationToken ct)
    {
        // Un directeur n'a pas de site : on ignore celui qui serait envoyé.
        if (role == RolePersonnel.Directeur || siteId is null || siteId == Guid.Empty)
        {
            return null;
        }

        Domain.Referentiel.Site? site = await sites.TrouverAsync(siteId.Value, ct);
        return site is null
            ? Erreur.Introuvable("Le site")
            : Sites.SiteFerme.Refus(site, "nouveaux membres du personnel");
    }

    public static async Task<Erreur?> LangueInconnueAsync(
        RolePersonnel role,
        IReadOnlyCollection<Guid> langues,
        ILangueDepot depot,
        CancellationToken ct)
    {
        // Seul un enseignant a des langues : pour les autres postes, le domaine les ignore.
        if (role != RolePersonnel.Enseignant)
        {
            return null;
        }

        HashSet<Guid> connues = (await depot.ListerAsync(ct)).Select(l => l.Id).ToHashSet();
        return langues.All(connues.Contains) ? null : Erreur.Introuvable("La langue");
    }
}
