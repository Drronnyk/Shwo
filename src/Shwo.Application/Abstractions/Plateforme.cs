using Shwo.Domain.Centres;

namespace Shwo.Application.Abstractions;

/// <summary>Un centre vu par l'administrateur de la plateforme : de quoi le reconnaître, rien de ses données.</summary>
public sealed record CentrePlateformeDto(Guid Id, string Nom, bool Actif, DateTimeOffset CreeLe, int NombreSites, int NombreApprenants);

/// <summary>
/// Les lectures et écritures de l'administrateur de la plateforme, qui portent sur tous les centres.
/// C'est le seul dépôt qui lit par-dessus le filtre de centre : il compte les sites et les apprenants
/// de chaque centre, sans jamais en renvoyer le contenu.
/// </summary>
public interface IPlateformeDepot
{
    /// <summary>Tous les centres, du plus ancien au plus récent.</summary>
    Task<IReadOnlyList<CentrePlateformeDto>> ListerCentresAsync(CancellationToken ct);

    Task<Centre?> TrouverCentreAsync(Guid id, CancellationToken ct);

    void AjouterCentre(Centre centre);

    /// <summary>Les adresses des administrateurs de la plateforme dont le compte est actif.</summary>
    Task<IReadOnlyList<string>> ListerEmailsAdministrateursAsync(CancellationToken ct);
}

/// <summary>Le centre de la personne connectée, pour l'onglet Paramètres et les reçus.</summary>
public interface ICentreDepot
{
    Task<Centre?> TrouverAsync(Guid id, CancellationToken ct);
}
