using Shwo.Application.Abstractions;
using Shwo.Domain.Ventes;

namespace Shwo.Application.Tests.Fakes;

public sealed class FauxClientDepot : IClientDepot
{
    public List<Client> Clients { get; } = [];

    public Task<Client?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Clients.SingleOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<Client>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Client>>(Clients.Where(c => siteId is null || c.SiteId == siteId).ToList());

    public Task<IReadOnlyList<Client>> ListerParIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Client>>(Clients.Where(c => ids.Contains(c.Id)).ToList());

    public void Ajouter(Client client) => Clients.Add(client);
}

public sealed class FauxVenteComptoirDepot : IVenteComptoirDepot
{
    public List<VenteComptoir> Ventes { get; } = [];

    public Task<VenteComptoir?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Ventes.SingleOrDefault(v => v.Id == id));

    public Task<IReadOnlyList<VenteComptoir>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<VenteComptoir>>(Ventes.Where(v => siteId is null || v.SiteId == siteId).ToList());

    public void Ajouter(VenteComptoir vente) => Ventes.Add(vente);
}
