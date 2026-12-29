namespace Shwo.Application.Abstractions;

/// <param name="ApprenantId">Celui qui a payé, apprenant ou client.</param>
/// <param name="EstPaiement">Vrai pour un paiement de cours, faux pour la vente d'un document.</param>
public sealed record OperationEnregistree(long NumeroRecu, Guid ApprenantId, bool EstPaiement);

public interface IReferencePaiementDepot
{
    /// <summary>
    /// Les paiements et les ventes du centre, tous sites confondus, qui portent cette référence, sans tenir compte
    /// des majuscules. Une opération annulée ne compte plus.
    /// </summary>
    Task<IReadOnlyList<OperationEnregistree>> TrouverAsync(string reference, CancellationToken ct);
}
