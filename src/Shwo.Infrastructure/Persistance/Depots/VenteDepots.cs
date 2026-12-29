using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Ventes;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class ClientDepot(ShwoDbContext db) : IClientDepot
{
    public Task<Client?> TrouverAsync(Guid id, CancellationToken ct) => db.Clients.SingleOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Client>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        await db.Clients.AsNoTracking().Where(c => siteId == null || c.SiteId == siteId).ToListAsync(ct);

    public async Task<IReadOnlyList<Client>> ListerParIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await db.Clients.AsNoTracking().Where(c => ids.Contains(c.Id)).ToListAsync(ct);

    public void Ajouter(Client client) => db.Clients.Add(client);
}

internal sealed class VenteComptoirDepot(ShwoDbContext db) : IVenteComptoirDepot
{
    public Task<VenteComptoir?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.VentesComptoir.SingleOrDefaultAsync(v => v.Id == id, ct);

    public async Task<IReadOnlyList<VenteComptoir>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        await db.VentesComptoir.AsNoTracking().Where(v => siteId == null || v.SiteId == siteId).ToListAsync(ct);

    public void Ajouter(VenteComptoir vente) => db.VentesComptoir.Add(vente);
}
