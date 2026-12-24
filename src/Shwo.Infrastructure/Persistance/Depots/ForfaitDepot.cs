using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Plateforme;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class ForfaitDepot(ShwoDbContext db) : IForfaitDepot
{
    public Task<List<Forfait>> ListerAsync(CancellationToken ct) => db.Forfaits.OrderBy(f => f.Ordre).ToListAsync(ct);

    public Task<bool> EstUtiliseAsync(Guid id, CancellationToken ct) =>
        db.Centres.AnyAsync(c => c.Abonnement != null && c.Abonnement.ForfaitId == id, ct);

    public void Ajouter(Forfait forfait) => db.Forfaits.Add(forfait);

    public void Supprimer(Forfait forfait) => db.Forfaits.Remove(forfait);
}
