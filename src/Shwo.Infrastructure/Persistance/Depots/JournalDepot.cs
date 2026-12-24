using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Journal;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class JournalDepot(ShwoDbContext db) : IJournalDepot
{
    public async Task<IReadOnlyList<EntreeJournal>> ListerAsync(
        CategorieJournal? categorie, int passer, int prendre, CancellationToken ct) =>
        await db.Journal
            .AsNoTracking()
            .Where(e => categorie == null || e.Categorie == categorie)
            .OrderByDescending(e => e.Le)
            .ThenByDescending(e => e.Id)
            .Skip(passer)
            .Take(prendre)
            .ToListAsync(ct);
}
