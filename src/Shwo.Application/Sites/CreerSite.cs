using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Sites;

public sealed record CreerSiteCommande(string Nom, string Ville);

/// <summary>
/// US-01 : le directeur crée un site. Deux sites ne peuvent pas avoir le même nom.
/// </summary>
public sealed class CreerSite(ISiteDepot sites, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerSiteCommande commande, CancellationToken ct = default)
    {
        Site site = Site.Creer(commande.Nom, commande.Ville);

        if (await sites.NomExisteAsync(site.Nom, ct))
        {
            return Erreur.Conflit($"Un site nommé « {site.Nom} » existe déjà.");
        }

        sites.Ajouter(site);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(site.Id);
    }
}
