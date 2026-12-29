using Shwo.Domain.Ventes;

namespace Shwo.Application.Abstractions;

public interface IClientDepot
{
    Task<Client?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Les clients d'un site (de tous les sites si siteId est null), en lecture seule.</summary>
    Task<IReadOnlyList<Client>> ListerParSiteAsync(Guid? siteId, CancellationToken ct);

    /// <summary>Les clients dont l'identifiant est dans la liste (les inconnus sont ignorés).</summary>
    Task<IReadOnlyList<Client>> ListerParIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);

    void Ajouter(Client client);
}

public interface IVenteComptoirDepot
{
    Task<VenteComptoir?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Les ventes au comptoir d'un site (de tous si siteId est null), annulées comprises, en lecture seule.</summary>
    Task<IReadOnlyList<VenteComptoir>> ListerParSiteAsync(Guid? siteId, CancellationToken ct);

    void Ajouter(VenteComptoir vente);
}
