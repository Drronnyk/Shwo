using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Abstractions;

/// <summary>Un centre vu par l'administrateur de la plateforme : de quoi le reconnaître, rien de ses données.</summary>
/// <param name="Abonnement">Null : un centre ouvert avant les abonnements. Rien ne lui est fermé.</param>
/// <param name="InvitationDirecteur">Null dès que le directeur a activé son compte.</param>
public sealed record CentrePlateformeDto(
    Guid Id, string Nom, bool Actif, DateTimeOffset CreeLe, int NombreSites, int NombreApprenants, AbonnementDto? Abonnement,
    InvitationDirecteurDto? InvitationDirecteur = null);

/// <summary>L'invitation que le directeur d'un centre n'a pas encore acceptée.</summary>
/// <param name="ExpireLe">Passé cette heure, le lien ne vaut plus rien : il faut renvoyer l'invitation.</param>
public sealed record InvitationDirecteurDto(string Email, DateTimeOffset? EnvoyeeLe, DateTimeOffset? ExpireLe);

/// <summary>Le forfait d'un centre et où il en est aujourd'hui.</summary>
/// <param name="Forfait">Le nom du forfait.</param>
/// <param name="Fin">L'échéance : l'accès se ferme ce jour-là.</param>
/// <param name="JoursRestants">Zéro le jour de l'échéance, négatif ensuite.</param>
public sealed record AbonnementDto(
    Guid ForfaitId, string Forfait, DateOnly Debut, DateOnly Fin, EtatAbonnement Etat, int JoursRestants)
{
    public static AbonnementDto? Depuis(Abonnement? abonnement, IEnumerable<Forfait> forfaits, DateOnly aujourdHui) =>
        abonnement is null
            ? null
            : new AbonnementDto(
                abonnement.ForfaitId, forfaits.Single(f => f.Id == abonnement.ForfaitId).Nom, abonnement.Debut, abonnement.Fin,
                abonnement.EtatLe(aujourdHui), abonnement.JoursRestantsLe(aujourdHui));
}

/// <summary>
/// Les lectures et écritures de l'administrateur de la plateforme, qui portent sur tous les centres.
/// C'est le seul dépôt qui lit par-dessus le filtre de centre : il compte les sites et les apprenants
/// de chaque centre, sans jamais en renvoyer le contenu.
/// </summary>
public interface IPlateformeDepot
{
    /// <summary>Tous les centres, du plus ancien au plus récent.</summary>
    /// <param name="aujourdHui">Sert à dire où en est chaque abonnement.</param>
    Task<IReadOnlyList<CentrePlateformeDto>> ListerCentresAsync(DateOnly aujourdHui, CancellationToken ct);

    /// <summary>Les centres dont l'abonnement finit entre ces deux jours, compris.</summary>
    Task<List<Centre>> ListerCentresFinissantAsync(DateOnly du, DateOnly au, CancellationToken ct);

    /// <summary>Les adresses des directeurs de ce centre dont le compte est actif.</summary>
    Task<IReadOnlyList<string>> ListerEmailsDirecteursAsync(Guid centreId, CancellationToken ct);

    Task<Centre?> TrouverCentreAsync(Guid id, CancellationToken ct);

    void AjouterCentre(Centre centre);

    /// <summary>Les adresses des administrateurs de la plateforme dont le compte est actif.</summary>
    Task<IReadOnlyList<string>> ListerEmailsAdministrateursAsync(CancellationToken ct);
}

/// <summary>Le centre de la personne connectée, pour l'onglet Paramètres et les reçus.</summary>
/// <param name="Actif">Faux : l'administrateur de la plateforme a bloqué le centre.</param>
/// <param name="Abonnement">Null : le centre n'en a pas, il garde son accès.</param>
public sealed record AccesCentre(bool Actif, Abonnement? Abonnement);

public interface ICentreDepot
{
    Task<Centre?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Ce qui ouvre ou ferme l'accès, sans charger le centre ni son logo : lu à chaque requête.</summary>
    Task<AccesCentre?> TrouverAccesAsync(Guid id, CancellationToken ct);

    /// <summary>L'abonnement seul, sans charger le centre ni son logo.</summary>
    Task<Abonnement?> TrouverAbonnementAsync(Guid id, CancellationToken ct);
}
