namespace Shwo.Application.Abstractions;

/// <summary>
/// Le périmètre de la personne connectée : les sites sur lesquels elle a le droit d'agir.
/// Implémenté dans l'API à partir du jeton ; les cas d'usage n'ont pas à connaître HTTP.
/// </summary>
public interface IPerimetreUtilisateur
{
    /// <summary>Null pour le directeur (tous les sites). Sinon, le seul site autorisé.</summary>
    Guid? SiteImpose { get; }

    /// <summary>
    /// Null pour le personnel. Pour un apprenant connecté à son espace : son propre Id.
    /// Il ne voit alors que ses données, même s'il partage son site avec d'autres apprenants.
    /// </summary>
    Guid? ApprenantImpose { get; }
}

public static class PerimetreExtensions
{
    public static bool Autorise(this IPerimetreUtilisateur perimetre, Guid siteId) =>
        perimetre.SiteImpose is null || perimetre.SiteImpose == siteId;

    /// <summary>Les données de cet apprenant, dans ce site : le site doit être autorisé, et l'apprenant aussi.</summary>
    public static bool AutoriseApprenant(this IPerimetreUtilisateur perimetre, Guid apprenantId, Guid siteId) =>
        perimetre.Autorise(siteId) && (perimetre.ApprenantImpose is null || perimetre.ApprenantImpose == apprenantId);
}
