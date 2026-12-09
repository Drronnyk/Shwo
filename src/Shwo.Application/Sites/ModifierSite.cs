using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Sites;

public sealed record ModifierSiteCommande(Guid SiteId, string Nom, string Ville);

/// <summary>
/// US-01 : le directeur corrige le nom ou la ville d'un site.
/// Le nom reste unique : on ne peut pas prendre celui d'un autre site.
/// </summary>
public sealed class ModifierSite(ISiteDepot sites, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<SiteDto>> ExecuterAsync(ModifierSiteCommande commande, CancellationToken ct = default)
    {
        Site? site = await sites.TrouverAsync(commande.SiteId, ct);
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        // On vérifie le doublon avant de toucher au site. Garder son propre nom,
        // ou n'en changer que les majuscules, n'est pas un doublon.
        string nouveauNom = commande.Nom?.Trim() ?? string.Empty;
        bool nomChange = !string.Equals(nouveauNom, site.Nom, StringComparison.OrdinalIgnoreCase);
        if (nomChange && await sites.NomExisteAsync(nouveauNom, ct))
        {
            return Erreur.Conflit($"Un site nommé « {nouveauNom} » existe déjà.");
        }

        site.Modifier(commande.Nom!, commande.Ville);

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<SiteDto>.Succes(SiteDto.Depuis(site));
    }
}
