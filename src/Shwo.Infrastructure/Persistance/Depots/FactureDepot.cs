using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Plateforme;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class FactureDepot(ShwoDbContext db) : IFactureDepot
{
    public async Task<IReadOnlyList<FactureDeCentre>> ListerAsync(Guid? centreId, CancellationToken ct) =>
        await db.Factures
            .Where(f => centreId == null || f.CentreId == centreId)
            .OrderByDescending(f => f.Numero)
            .Join(db.Centres, f => f.CentreId, c => c.Id, (f, c) => new FactureDeCentre(f, c.Nom))
            .ToListAsync(ct);

    public Task<Facture?> TrouverAsync(Guid id, CancellationToken ct) => db.Factures.SingleOrDefaultAsync(f => f.Id == id, ct);

    public async Task<long> DernierNumeroAsync(CancellationToken ct) => await db.Factures.MaxAsync(f => (long?)f.Numero, ct) ?? 0;

    public void Ajouter(Facture facture) => db.Factures.Add(facture);

    public Task<EmetteurFactures?> TrouverEmetteurAsync(CancellationToken ct) => db.EmetteursFactures.SingleOrDefaultAsync(ct);

    public void AjouterEmetteur(EmetteurFactures emetteur) => db.EmetteursFactures.Add(emetteur);
}
