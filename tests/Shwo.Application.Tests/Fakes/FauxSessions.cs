using Shwo.Application.Abstractions;
using Shwo.Domain.Examens;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;

namespace Shwo.Application.Tests.Fakes;

public sealed class FauxSessionDepot : ISessionDepot
{
    public List<Session> Sessions { get; } = [];

    /// <summary>Les sessions demandées avec verrou : prendre une place sans verrou laisserait passer deux guichets.</summary>
    public List<Guid> Verrouillees { get; } = [];

    public Task<Session?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Sessions.SingleOrDefault(s => s.Id == id));

    public Task<Session?> TrouverEtVerrouillerAsync(Guid id, CancellationToken ct)
    {
        Verrouillees.Add(id);
        return TrouverAsync(id, ct);
    }

    public Task<IReadOnlyList<Session>> ListerAsync(Guid? siteId, DateOnly? finiesAvant, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Session>>(Sessions
            .Where(s => (siteId is null || s.SiteId == siteId) && (finiesAvant is null || s.DateFin > finiesAvant))
            .ToList());

    public void Ajouter(Session session) => Sessions.Add(session);

    public void Supprimer(Session session) => Sessions.Remove(session);

    /// <summary>Raccourci des tests : une session de cours déjà ouverte.</summary>
    public Guid Cours(Guid siteId, Guid langueId, Niveau niveau, DateOnly debut, int semaines = 12)
    {
        Session session = Session.CreerCours(siteId, langueId, niveau, debut, debut.AddDays(7 * semaines));
        Sessions.Add(session);
        return session.Id;
    }
}

public sealed class FauxCreneauDepot : ICreneauDepot
{
    public List<Creneau> Creneaux { get; } = [];

    public Task<Creneau?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Creneaux.SingleOrDefault(c => c.Id == id));

    public Task<IReadOnlyList<Creneau>> ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Creneau>>(Creneaux.ToList());

    public Task<bool> NomExisteAsync(string nom, Guid? sauf, CancellationToken ct) =>
        Task.FromResult(Creneaux.Any(c => c.Id != sauf && string.Equals(c.Nom, nom.Trim(), StringComparison.OrdinalIgnoreCase)));

    public void Ajouter(Creneau creneau) => Creneaux.Add(creneau);
}

public sealed class FauxExamenDepot : IExamenDepot
{
    public List<Examen> Examens { get; } = [];

    public Task<Examen?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Examens.SingleOrDefault(e => e.Id == id));

    public Task<IReadOnlyList<Examen>> ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Examen>>(Examens.ToList());

    public Task<bool> ExisteAsync(string nom, Guid langueId, Niveau niveau, Guid? sauf, CancellationToken ct) =>
        Task.FromResult(Examens.Any(e => e.Id != sauf && e.LangueId == langueId && e.Niveau == niveau
            && string.Equals(e.Nom, nom.Trim(), StringComparison.OrdinalIgnoreCase)));

    public void Ajouter(Examen examen) => Examens.Add(examen);
}
