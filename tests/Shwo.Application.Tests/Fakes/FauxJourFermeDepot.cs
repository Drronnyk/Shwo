using Shwo.Application.Abstractions;
using Shwo.Domain.Calendrier;

namespace Shwo.Application.Tests.Fakes;

public sealed class FauxJourFermeDepot : IJourFermeDepot
{
    public List<JourFerme> Jours { get; } = [];

    public Task<JourFerme?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Jours.SingleOrDefault(j => j.Id == id));

    public Task<IReadOnlyList<JourFerme>> ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<JourFerme>>(Jours.OrderBy(j => j.Debut).ThenBy(j => j.Fin).ToList());

    public void Ajouter(JourFerme jour) => Jours.Add(jour);

    public void Supprimer(JourFerme jour) => Jours.Remove(jour);
}
