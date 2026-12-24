using Shwo.Domain.Plateforme;

namespace Shwo.Application.Abstractions;

/// <summary>Les abonnements à Shwo. Ils sont communs à toute la plateforme : aucun centre ne les possède.</summary>
public interface IForfaitDepot
{
    /// <summary>Tous les forfaits, dans l'ordre de la page. Il n'y en a que quelques-uns : on les lit toujours ensemble.</summary>
    Task<List<Forfait>> ListerAsync(CancellationToken ct);

    /// <summary>Vrai si l'abonnement d'au moins un centre porte ce forfait.</summary>
    Task<bool> EstUtiliseAsync(Guid id, CancellationToken ct);

    void Ajouter(Forfait forfait);

    void Supprimer(Forfait forfait);
}
