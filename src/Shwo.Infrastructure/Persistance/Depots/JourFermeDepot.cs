using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Calendrier;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class JourFermeDepot(ShwoDbContext db) : IJourFermeDepot
{
    public Task<JourFerme?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.JoursFermes.SingleOrDefaultAsync(j => j.Id == id, ct);

    public async Task<IReadOnlyList<JourFerme>> ListerAsync(CancellationToken ct) =>
        await db.JoursFermes.AsNoTracking().OrderBy(j => j.Debut).ThenBy(j => j.Fin).ToListAsync(ct);

    public void Ajouter(JourFerme jour) => db.JoursFermes.Add(jour);

    public void Supprimer(JourFerme jour) => db.JoursFermes.Remove(jour);
}
