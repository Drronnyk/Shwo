using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Inscriptions;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class ReferencePaiementDepot(ShwoDbContext db) : IReferencePaiementDepot
{
    public async Task<IReadOnlyList<OperationEnregistree>> TrouverAsync(string reference, CancellationToken ct)
    {
        string cherchee = reference.ToUpperInvariant();
        List<OperationEnregistree> trouvees = await db.Inscriptions
            .SelectMany(i => i.Paiements.Where(p => !p.EstAnnule && p.Reference!.ToUpper() == cherchee), (i, p) => new { p.NumeroRecu, i.ApprenantId })
            .Select(p => new OperationEnregistree(p.NumeroRecu, p.ApprenantId, true))
            .ToListAsync(ct);
        trouvees.AddRange(await db.Inscriptions
            .SelectMany(i => i.Ventes.Where(v => !v.EstAnnulee && v.Reference!.ToUpper() == cherchee), (i, v) => new { v.NumeroRecu, i.ApprenantId })
            .Select(v => new OperationEnregistree(v.NumeroRecu, v.ApprenantId, false))
            .ToListAsync(ct));
        trouvees.AddRange(await db.VentesComptoir
            .Where(v => !v.Vente.EstAnnulee && v.Vente.Reference!.ToUpper() == cherchee)
            .Select(v => new OperationEnregistree(v.Vente.NumeroRecu, v.ApprenantId, false))
            .ToListAsync(ct));
        return trouvees;
    }
}
