using Shwo.Domain.Ventes;

namespace Shwo.Application.Abstractions;

public interface IVenteComptoirDepot
{
    Task<VenteComptoir?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Les ventes au comptoir d'un site (de tous si siteId est null), annulées comprises, en lecture seule.</summary>
    Task<IReadOnlyList<VenteComptoir>> ListerParSiteAsync(Guid? siteId, CancellationToken ct);

    void Ajouter(VenteComptoir vente);
}
