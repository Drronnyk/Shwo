using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Abstractions;

// Les dépôts sont définis ici, dans l'Application, et implémentés dans l'Infrastructure (J6-J7).
// C'est l'inversion de dépendance : l'Application dit ce dont elle a besoin, pas comment le faire.

public interface ISiteDepot
{
    Task<Site?> TrouverAsync(Guid id, CancellationToken ct);

    Task<bool> NomExisteAsync(string nom, CancellationToken ct);

    Task<IReadOnlyList<Site>> ListerAsync(CancellationToken ct);

    void Ajouter(Site site);
}

public interface ILangueDepot
{
    Task<Langue?> TrouverAsync(Guid id, CancellationToken ct);

    Task<bool> CodeExisteAsync(string code, CancellationToken ct);

    Task<IReadOnlyList<Langue>> ListerAsync(CancellationToken ct);

    void Ajouter(Langue langue);
}

public interface ITarifDepot
{
    Task<Tarif?> TrouverAsync(Guid id, CancellationToken ct);

    Task<bool> ExisteAsync(Guid langueId, Niveau niveau, CancellationToken ct);

    Task<IReadOnlyList<Tarif>> ListerAsync(CancellationToken ct);

    void Ajouter(Tarif tarif);
}

public interface IApprenantDepot
{
    Task<Apprenant?> TrouverAsync(Guid id, CancellationToken ct);

    Task<bool> TelephoneExisteAsync(Telephone telephone, CancellationToken ct);

    /// <summary>
    /// Recherche par nom, prénom ou téléphone (US-05), limitée à un site si siteId est fourni.
    /// </summary>
    Task<IReadOnlyList<Apprenant>> RechercherAsync(string texte, Guid? siteId, int limite, CancellationToken ct);

    void Ajouter(Apprenant apprenant);
}

public interface IInscriptionDepot
{
    Task<Inscription?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Les inscriptions actives, complètes et suivies : la tâche quotidienne leur ajoute
    /// des mensualités, puis l'unité de travail les sauvegarde.
    /// </summary>
    Task<IReadOnlyList<Inscription>> ListerActivesAsync(CancellationToken ct);

    Task<IReadOnlyList<Inscription>> ListerParApprenantAsync(Guid apprenantId, CancellationToken ct);

    void Ajouter(Inscription inscription);
}

/// <summary>
/// Enregistre en une seule fois toutes les modifications d'un cas d'usage :
/// soit tout est sauvegardé, soit rien.
/// </summary>
public interface IUniteDeTravail
{
    Task SauvegarderAsync(CancellationToken ct);
}
