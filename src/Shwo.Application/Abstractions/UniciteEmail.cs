namespace Shwo.Application.Abstractions;

/// <summary>Où une adresse e-mail est déjà employée.</summary>
public enum NatureUsageEmail
{
    Apprenant,
    MembrePersonnel,
    Compte,
}

/// <summary>Une fiche ou un compte qui porte l'adresse, quel que soit son centre.</summary>
/// <param name="Id">L'Id de l'apprenant, du membre du personnel ou du compte.</param>
/// <param name="ApprenantId">Pour un compte apprenant : l'apprenant dont c'est l'espace. Null sinon.</param>
/// <param name="EstDirecteur">Un directeur ou un administrateur de Shwo : son adresse lui est réservée sur toute la plateforme.</param>
public sealed record UsageEmail(NatureUsageEmail Nature, Guid Id, Guid CentreId, Guid? ApprenantId = null, bool EstDirecteur = false);

/// <summary>
/// L'Infrastructure cherche une adresse partout (apprenants, personnel, comptes), sans le filtre de centre ; la règle de ce qui est permis vit dans l'Application (<see cref="Common.ControleEmail"/>).
/// </summary>
public interface IUniciteEmail
{
    /// <summary>Toutes les fiches et tous les comptes qui portent déjà cette adresse (casse et espaces ignorés).</summary>
    Task<IReadOnlyList<UsageEmail>> UsagesAsync(string email, CancellationToken ct);
}
