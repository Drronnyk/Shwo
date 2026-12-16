namespace Shwo.Application.Abstractions;

/// <summary>
/// Le centre de langues de la personne connectée. Toutes les données lues ou enregistrées
/// pendant la requête appartiennent à ce centre : l'Infrastructure pose l'étiquette et filtre
/// d'elle-même, les cas d'usage n'ont pas à s'en occuper.
/// </summary>
public interface ICentreCourant
{
    /// <summary>
    /// Null quand personne n'est connecté (la connexion elle-même, le démarrage de l'API) :
    /// aucun filtre ne s'applique alors, et rien ne peut être enregistré dans une table d'un centre.
    /// </summary>
    Guid? CentreId { get; }
}
