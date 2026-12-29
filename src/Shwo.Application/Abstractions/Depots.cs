using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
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

    /// <summary>Le prix d'une langue à un niveau dans un site, s'il est fixé.</summary>
    Task<Tarif?> TrouverAsync(Guid langueId, Guid siteId, Niveau niveau, CancellationToken ct);

    Task<bool> ExisteAsync(Guid langueId, Guid siteId, Niveau niveau, CancellationToken ct);

    Task<IReadOnlyList<Tarif>> ListerAsync(CancellationToken ct);

    /// <summary>La grille d'une langue, suivie : le directeur la modifie.</summary>
    Task<IReadOnlyList<Tarif>> ListerParLangueAsync(Guid langueId, CancellationToken ct);

    void Ajouter(Tarif tarif);

    void Retirer(Tarif tarif);
}

public interface IApprenantDepot
{
    Task<Apprenant?> TrouverAsync(Guid id, CancellationToken ct);

    Task<bool> TelephoneExisteAsync(Telephone telephone, CancellationToken ct);

    /// <summary>
    /// Recherche par nom, prénom ou téléphone (US-05), limitée à un site si siteId est fourni.
    /// Les apprenants archivés n'en font pas partie.
    /// </summary>
    Task<IReadOnlyList<Apprenant>> RechercherAsync(string texte, Guid? siteId, int limite, CancellationToken ct);

    /// <summary>
    /// Tous les apprenants d'un site (de tous les sites si siteId est null), en lecture seule, sauf les archivés.
    /// </summary>
    Task<IReadOnlyList<Apprenant>> ListerParSiteAsync(Guid? siteId, CancellationToken ct);

    /// <summary>Les apprenants archivés d'un site (de tous les sites si siteId est null), en lecture seule.</summary>
    Task<IReadOnlyList<Apprenant>> ListerArchivesAsync(Guid? siteId, CancellationToken ct);

    /// <summary>Les apprenants dont l'identifiant est dans la liste (les inconnus sont ignorés).</summary>
    Task<IReadOnlyList<Apprenant>> ListerParIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct);

    void Ajouter(Apprenant apprenant);
}

public interface IInscriptionDepot
{
    Task<Inscription?> TrouverAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<Inscription>> ListerParApprenantAsync(Guid apprenantId, CancellationToken ct);

    /// <summary>
    /// Toutes les inscriptions d'un site (de tous les sites si siteId est null), quel que soit leur statut,
    /// en lecture seule : une inscription terminée peut encore avoir des dettes.
    /// </summary>
    Task<IReadOnlyList<Inscription>> ListerParSiteAsync(Guid? siteId, CancellationToken ct);

    /// <summary>Les inscriptions d'une session, terminées comprises, suivies : elles bougent avec ses dates.</summary>
    Task<IReadOnlyList<Inscription>> ListerParSessionAsync(Guid sessionId, CancellationToken ct);

    /// <summary>Les places prises dans une session : une inscription suspendue garde la sienne, une terminée ou annulée la libère.</summary>
    Task<int> CompterPlacesPrisesAsync(Guid sessionId, CancellationToken ct);

    /// <summary>Les places prises, session par session, dans un site (tous si siteId est null). Une session vide n'y figure pas.</summary>
    Task<IReadOnlyDictionary<Guid, int>> PlacesPrisesAsync(Guid? siteId, CancellationToken ct);

    void Ajouter(Inscription inscription);
}

public interface IMembrePersonnelDepot
{
    Task<MembrePersonnel?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Le personnel d'un site et les directeurs, qui travaillent sur tous les sites (tout le personnel si siteId est null),
    /// actifs ou non, en lecture seule.
    /// </summary>
    Task<IReadOnlyList<MembrePersonnel>> ListerParSiteAsync(Guid? siteId, CancellationToken ct);

    void Ajouter(MembrePersonnel membre);
}

/// <summary>
/// Enregistre en une seule fois toutes les modifications d'un cas d'usage :
/// soit tout est sauvegardé, soit rien.
/// </summary>
public interface IUniteDeTravail
{
    Task SauvegarderAsync(CancellationToken ct);

    /// <summary>
    /// Exécute un travail qui enregistre en plusieurs fois (un centre puis le compte de son directeur…)
    /// dans une seule transaction : si le résultat est un échec, ou en cas d'exception, rien n'est gardé.
    /// </summary>
    Task<Resultat<T>> EnTransactionAsync<T>(Func<Task<Resultat<T>>> travail, CancellationToken ct);
}
