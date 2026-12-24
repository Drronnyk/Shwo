using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Sites;

/// <summary>Le directeur place un site à son point exact sur la carte, le déplace ou l'en retire.</summary>
/// <remarks>
/// Séparé de <see cref="ModifierSite"/>, qui efface ce qu'on ne lui envoie pas : corriger un numéro de téléphone
/// ne doit pas faire perdre la position.
/// </remarks>
public sealed class LocaliserSite(ISiteDepot sites, IUniteDeTravail uniteDeTravail)
{
    public Task<Resultat<SiteDto>> PlacerAsync(Guid siteId, decimal latitude, decimal longitude, CancellationToken ct = default) =>
        AppliquerAsync(siteId, () => PositionGeographique.Creer(latitude, longitude), ct);

    public Task<Resultat<SiteDto>> RetirerAsync(Guid siteId, CancellationToken ct = default) =>
        AppliquerAsync(siteId, () => null, ct);

    private async Task<Resultat<SiteDto>> AppliquerAsync(Guid siteId, Func<PositionGeographique?> position, CancellationToken ct)
    {
        Site? site = await sites.TrouverAsync(siteId, ct);
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        site.Localiser(position());
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<SiteDto>.Succes(SiteDto.Depuis(site));
    }
}
