using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Documents;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class DocumentDepot(ShwoDbContext db) : IDocumentDepot
{
    public Task<Document?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Documents.SingleOrDefaultAsync(d => d.Id == id, ct);

    public async Task<IReadOnlyList<Document>> ListerAsync(CancellationToken ct) =>
        await db.Documents.AsNoTracking().OrderBy(d => d.Titre).ToListAsync(ct);

    public Task<bool> TitreExisteAsync(string titre, Guid? sauf, CancellationToken ct)
    {
        string cherche = titre.Trim().ToLower();
        return db.Documents.AnyAsync(d => d.Id != sauf && d.Titre.ToLower() == cherche, ct);
    }

    public async Task<IReadOnlyList<MouvementStock>> ListerMouvementsAsync(Guid documentId, Guid? siteId, int limite, CancellationToken ct) =>
        await db.Set<MouvementStock>()
            .AsNoTracking()
            .Where(m => EF.Property<Guid>(m, "DocumentId") == documentId && (siteId == null || m.SiteId == siteId))
            .OrderByDescending(m => m.Le)
            .Take(limite)
            .ToListAsync(ct);

    public void Ajouter(Document document) => db.Documents.Add(document);
}
