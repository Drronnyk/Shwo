using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Examens;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;

namespace Shwo.Infrastructure.Persistance.Depots;

internal sealed class SessionDepot(ShwoDbContext db) : ISessionDepot
{
    public Task<Session?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Sessions.SingleOrDefaultAsync(s => s.Id == id, ct);

    public async Task<Session?> TrouverEtVerrouillerAsync(Guid id, CancellationToken ct)
    {
        // FOR UPDATE : une autre transaction qui veut la même ligne attend la fin de celle-ci.
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM sessions WHERE "Id" = {id} FOR UPDATE""", ct);
        return await TrouverAsync(id, ct);
    }

    public async Task<IReadOnlyList<Session>> ListerAsync(Guid? siteId, DateOnly? finiesAvant, CancellationToken ct) =>
        await db.Sessions
            .AsNoTracking()
            .Where(s => (siteId == null || s.SiteId == siteId) && (finiesAvant == null || s.DateFin > finiesAvant))
            .ToListAsync(ct);

    public void Ajouter(Session session) => db.Sessions.Add(session);

    public void Supprimer(Session session) => db.Sessions.Remove(session);
}

internal sealed class CreneauDepot(ShwoDbContext db) : ICreneauDepot
{
    public Task<Creneau?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Creneaux.SingleOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Creneau>> ListerAsync(CancellationToken ct) =>
        await db.Creneaux.AsNoTracking().ToListAsync(ct);

    public Task<bool> NomExisteAsync(string nom, Guid? sauf, CancellationToken ct)
    {
        string cherche = nom.Trim().ToLower();
        return db.Creneaux.AnyAsync(c => c.Id != sauf && c.Nom.ToLower() == cherche, ct);
    }

    public void Ajouter(Creneau creneau) => db.Creneaux.Add(creneau);
}

internal sealed class ExamenDepot(ShwoDbContext db) : IExamenDepot
{
    public Task<Examen?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Examens.SingleOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<Examen>> ListerAsync(CancellationToken ct) =>
        await db.Examens.AsNoTracking().ToListAsync(ct);

    public Task<bool> ExisteAsync(string nom, Guid langueId, Niveau niveau, Guid? sauf, CancellationToken ct)
    {
        string cherche = nom.Trim().ToLower();
        return db.Examens.AnyAsync(
            e => e.Id != sauf && e.LangueId == langueId && e.Niveau == niveau && e.Nom.ToLower() == cherche, ct);
    }

    public void Ajouter(Examen examen) => db.Examens.Add(examen);
}
