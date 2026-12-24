using Shwo.Domain.Plateforme;

namespace Shwo.Application.Abstractions;

/// <summary>Une facture et le nom actuel du centre qui la reçoit.</summary>
public sealed record FactureDeCentre(Facture Facture, string Centre);

/// <summary>
/// Les factures d'abonnement et la fiche de l'émetteur. Elles appartiennent à la plateforme : aucun filtre de centre ne s'y
/// applique, chaque lecture faite pour un directeur doit donc donner son centre.
/// </summary>
public interface IFactureDepot
{
    /// <summary>De la plus récente à la plus ancienne.</summary>
    /// <param name="centreId">Null : celles de tous les centres, pour l'administrateur.</param>
    Task<IReadOnlyList<FactureDeCentre>> ListerAsync(Guid? centreId, CancellationToken ct);

    Task<Facture?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Zéro tant qu'aucune facture n'existe.</summary>
    Task<long> DernierNumeroAsync(CancellationToken ct);

    void Ajouter(Facture facture);

    /// <summary>Null tant que l'administrateur n'a rien réglé.</summary>
    Task<EmetteurFactures?> TrouverEmetteurAsync(CancellationToken ct);

    void AjouterEmetteur(EmetteurFactures emetteur);
}
