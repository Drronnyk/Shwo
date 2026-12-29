using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Ventes;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class VenteComptoirDepot(ShwoDbContext db) : IVenteComptoirDepot
{
    public Task<VenteComptoir?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.VentesComptoir.SingleOrDefaultAsync(v => v.Id == id, ct);

    public async Task<IReadOnlyList<VenteComptoir>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        await db.VentesComptoir.AsNoTracking().Where(v => siteId == null || v.SiteId == siteId).ToListAsync(ct);

    public void Ajouter(VenteComptoir vente) => db.VentesComptoir.Add(vente);
}
