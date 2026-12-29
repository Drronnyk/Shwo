using Shwo.Application.Abstractions;
using Shwo.Domain.Ventes;

namespace Shwo.Application.Tests.Fakes;

public sealed class FauxVenteComptoirDepot : IVenteComptoirDepot
{
    public List<VenteComptoir> Ventes { get; } = [];

    public Task<VenteComptoir?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Ventes.SingleOrDefault(v => v.Id == id));

    public Task<IReadOnlyList<VenteComptoir>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<VenteComptoir>>(Ventes.Where(v => siteId is null || v.SiteId == siteId).ToList());

    public void Ajouter(VenteComptoir vente) => Ventes.Add(vente);
}
