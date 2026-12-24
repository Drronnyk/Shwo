using Shwo.Domain.Calendrier;

namespace Shwo.Application.Abstractions;

public interface IJourFermeDepot
{
    Task<JourFerme?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Tous les jours fermés du centre, du plus ancien au plus récent.</summary>
    Task<IReadOnlyList<JourFerme>> ListerAsync(CancellationToken ct);

    void Ajouter(JourFerme jour);

    void Supprimer(JourFerme jour);
}
