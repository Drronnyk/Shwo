using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Application.Documents;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;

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

    public async Task<IReadOnlyList<SortiesSiteDto>> CompterSortiesAsync(Guid documentId, Guid? siteId, CancellationToken ct)
    {
        var mouvements = await db.Set<MouvementStock>()
            .Where(m => EF.Property<Guid>(m, "DocumentId") == documentId && (siteId == null || m.SiteId == siteId))
            .GroupBy(m => new { m.SiteId, m.Type })
            .Select(g => new { g.Key.SiteId, g.Key.Type, Quantite = g.Sum(m => m.Quantite) })
            .ToListAsync(ct);

        var promis = await db.Inscriptions
            .Where(i => (i.Statut == StatutInscription.Active || i.Statut == StatutInscription.Suspendue) && (siteId == null || i.SiteId == siteId))
            .SelectMany(i => i.LivresCompris.Where(l => l.DocumentId == documentId && l.RemisLe == null), (i, _) => i.SiteId)
            .GroupBy(id => id)
            .Select(g => new { SiteId = g.Key, Nombre = g.Count() })
            .ToListAsync(ct);

        int Total(Guid site, TypeMouvementStock type) =>
            mouvements.Where(m => m.SiteId == site && m.Type == type).Sum(m => m.Quantite);

        return mouvements.Select(m => m.SiteId)
            .Union(promis.Select(p => p.SiteId))
            .Select(site => new SortiesSiteDto(
                site,
                Total(site, TypeMouvementStock.Vente) - Total(site, TypeMouvementStock.RetourVente),
                Total(site, TypeMouvementStock.Remise) - Total(site, TypeMouvementStock.RetourRemise),
                promis.SingleOrDefault(p => p.SiteId == site)?.Nombre ?? 0))
            .ToList();
    }

    public void Ajouter(Document document) => db.Documents.Add(document);
}
