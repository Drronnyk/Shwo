using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Sites;

/// <param name="Telephone">Facultatif : saisi comme au guichet (« 233 42 00 00 »).</param>
/// <param name="Horaires">Facultatifs : les jours d'ouverture, chacun avec son heure d'ouverture et de fermeture.</param>
/// <param name="Pays">Le code ISO à deux lettres ; le Cameroun s'il n'est pas précisé.</param>
public sealed record CreerSiteCommande(
    string Nom,
    string Ville,
    string? Adresse = null,
    string? Telephone = null,
    IReadOnlyList<HoraireDto>? Horaires = null,
    string? Pays = null);

/// <summary>
/// US-01 : le directeur crée un site, ouvert dès sa création. Deux sites ne peuvent pas avoir le même nom.
/// Le responsable se choisit ensuite, parmi le personnel rattaché au site.
/// </summary>
public sealed class CreerSite(ISiteDepot sites, IUniteDeTravail uniteDeTravail, LimitesDuForfait limites)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerSiteCommande commande, CancellationToken ct = default)
    {
        Site site = Site.Creer(commande.Nom, commande.Ville, commande.Pays ?? Site.PaysParDefaut);
        site.ModifierCoordonnees(commande.Adresse, Coordonnees.Telephone(commande.Telephone));
        site.DefinirHoraires(Horaires.Depuis(commande.Horaires));

        if (await sites.NomExisteAsync(site.Nom, ct))
        {
            return Erreur.Conflit($"Un site nommé « {site.Nom} » existe déjà.");
        }

        if (await limites.RefusAsync(RessourceForfait.Emplacements, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        sites.Ajouter(site);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(site.Id);
    }
}

internal static class Coordonnees
{
    /// <summary>Un numéro vide veut dire « pas de téléphone ».</summary>
    public static Domain.ValueObjects.Telephone? Telephone(string? numero) =>
        string.IsNullOrWhiteSpace(numero) ? null : Domain.ValueObjects.Telephone.Creer(numero);
}
