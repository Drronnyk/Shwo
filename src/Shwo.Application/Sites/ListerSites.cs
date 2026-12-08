using Shwo.Application.Abstractions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Sites;

public sealed record SiteDto(Guid Id, string Nom, string Ville)
{
    public static SiteDto Depuis(Site site) => new(site.Id, site.Nom, site.Ville);
}

/// <summary>
/// La liste des sites, pour les choix à l'écran (enregistrer un apprenant, filtrer une recherche).
/// Une secrétaire ou un enseignant ne voit que son propre site.
/// </summary>
public sealed class ListerSites(ISiteDepot sites, IPerimetreUtilisateur perimetre)
{
    public async Task<IReadOnlyList<SiteDto>> ExecuterAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Site> tous = await sites.ListerAsync(ct);

        return tous.Where(s => perimetre.Autorise(s.Id)).Select(SiteDto.Depuis).ToList();
    }
}
