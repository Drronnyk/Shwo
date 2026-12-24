using Shwo.Application.Abstractions;
using Shwo.Domain.Apprenants;

namespace Shwo.Application.Apprenants;

public sealed record RechercherApprenantsRequete(string Texte, Guid? SiteId);

/// <summary>
/// US-05 : retrouver un apprenant en quelques secondes au guichet, par nom ou par téléphone.
/// </summary>
public sealed class RechercherApprenants(IApprenantDepot apprenants, IPerimetreUtilisateur perimetre)
{
    public const int LongueurMinimale = 2;
    public const int NombreMaxResultats = 20;

    public async Task<IReadOnlyList<ApprenantDto>> ExecuterAsync(
        RechercherApprenantsRequete requete,
        CancellationToken ct = default)
    {
        string texte = requete.Texte?.Trim() ?? string.Empty;

        // Une recherche sur une seule lettre renverrait presque tout le monde : on ne la lance pas.
        if (texte.Length < LongueurMinimale)
        {
            return [];
        }

        IReadOnlyList<Apprenant> trouves = await apprenants.RechercherAsync(
            texte,
            // Une secrétaire cherche toujours dans son site, quel que soit le site demandé.
            perimetre.SiteImpose ?? requete.SiteId,
            NombreMaxResultats,
            ct);

        return trouves.Select(a => ApprenantDto.Depuis(a)).ToList();
    }
}
