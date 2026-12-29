using Shwo.Domain.Examens;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;

namespace Shwo.Application.Abstractions;

public interface ISessionDepot
{
    Task<Session?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// La session, verrouillée jusqu'à la fin de la transaction : un second guichet qui voudrait la dernière place
    /// attend, puis la trouve prise. À n'appeler que dans IUniteDeTravail.EnTransactionAsync.
    /// </summary>
    Task<Session?> TrouverEtVerrouillerAsync(Guid id, CancellationToken ct);

    /// <summary>Les sessions d'un site (de tous si siteId est null), en lecture seule.</summary>
    /// <param name="finiesAvant">Laisse de côté celles déjà finies à cette date. Null : toutes.</param>
    Task<IReadOnlyList<Session>> ListerAsync(Guid? siteId, DateOnly? finiesAvant, CancellationToken ct);

    void Ajouter(Session session);

    /// <summary>Seulement une session qui n'a jamais eu d'inscrit : les dossiers gardent leur session pour toujours.</summary>
    void Supprimer(Session session);
}

public interface ICreneauDepot
{
    Task<Creneau?> TrouverAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<Creneau>> ListerAsync(CancellationToken ct);

    Task<bool> NomExisteAsync(string nom, Guid? sauf, CancellationToken ct);

    void Ajouter(Creneau creneau);
}

public interface IExamenDepot
{
    Task<Examen?> TrouverAsync(Guid id, CancellationToken ct);

    Task<IReadOnlyList<Examen>> ListerAsync(CancellationToken ct);

    /// <summary>Un autre examen de cette langue porte déjà ce nom à ce niveau.</summary>
    Task<bool> ExisteAsync(string nom, Guid langueId, Niveau niveau, Guid? sauf, CancellationToken ct);

    void Ajouter(Examen examen);
}
