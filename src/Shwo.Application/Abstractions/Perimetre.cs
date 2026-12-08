namespace Shwo.Application.Abstractions;

/// <summary>
/// Le périmètre de la personne connectée : les sites sur lesquels elle a le droit d'agir.
/// Implémenté dans l'API à partir du jeton ; les cas d'usage n'ont pas à connaître HTTP.
/// </summary>
public interface IPerimetreUtilisateur
{
    /// <summary>Null pour le directeur (tous les sites). Sinon, le seul site autorisé.</summary>
    Guid? SiteImpose { get; }
}

public static class PerimetreExtensions
{
    public static bool Autorise(this IPerimetreUtilisateur perimetre, Guid siteId) =>
        perimetre.SiteImpose is null || perimetre.SiteImpose == siteId;
}
