using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Sites;

/// <param name="Pays">Le code ISO à deux lettres (« CM »).</param>
/// <param name="Position">Le point exact, ou null pour un site qui n'est pas (ou plus) sur la carte.</param>
public sealed record LocaliserSiteCommande(Guid SiteId, string Pays, string Ville, PositionDto? Position = null);

/// <summary>Le directeur dit où est un site : son pays, sa ville et son point exact sur la carte.</summary>
/// <remarks>
/// Séparé de <see cref="ModifierSite"/>, qui efface ce qu'on ne lui envoie pas : corriger un numéro de téléphone
/// ne doit pas faire perdre la position.
/// </remarks>
public sealed class LocaliserSite(ISiteDepot sites, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<SiteDto>> ExecuterAsync(LocaliserSiteCommande commande, CancellationToken ct = default)
    {
        Site? site = await sites.TrouverAsync(commande.SiteId, ct);
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        PositionGeographique? position = commande.Position is { } p ? PositionGeographique.Creer(p.Latitude, p.Longitude) : null;
        site.Localiser(commande.Pays, commande.Ville, position);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<SiteDto>.Succes(SiteDto.Depuis(site));
    }
}
