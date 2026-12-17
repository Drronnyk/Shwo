using Shwo.Application.Common;

namespace Shwo.Application.Abstractions;

/// <summary>Qui est connecté : ce qu'on met dans le jeton et ce que les cas d'usage consultent.</summary>
/// <param name="ApprenantId">Pour un compte apprenant : l'apprenant dont c'est l'espace. Null pour le personnel.</param>
/// <param name="CentreId">Le centre de langues du compte : il ne voit que les données de ce centre.</param>
/// <param name="EstAdministrateurPlateforme">
/// Vrai pour qui administre la plateforme (créer, suspendre des centres). Ce n'est pas un rôle : le compte garde
/// le sien (Directeur de son centre), et ce drapeau s'y ajoute.
/// </param>
public sealed record UtilisateurConnecte(
    Guid Id, string Email, string Role, Guid? SiteId, Guid? ApprenantId = null, Guid? CentreId = null, bool EstAdministrateurPlateforme = false);

/// <summary>
/// Un compte dont le mot de passe vient d'être vérifié, avec son tampon de sécurité.
/// Le tampon change à chaque désactivation, changement de rôle ou de mot de passe :
/// un jeton qui porte un ancien tampon n'est plus accepté.
/// </summary>
public sealed record IdentiteVerifiee(UtilisateurConnecte Utilisateur, string Tampon);

/// <summary>Un compte du personnel, tel que le directeur le voit dans la liste.</summary>
public sealed record CompteDto(Guid Id, string Email, string Role, Guid? SiteId, bool Actif, Guid? ApprenantId = null);

/// <summary>
/// Les comptes utilisateurs. L'implémentation (ASP.NET Core Identity) est dans l'Infrastructure :
/// l'Application ne sait pas comment les mots de passe sont hachés ni stockés.
/// </summary>
public interface IServiceIdentite
{
    /// <summary>
    /// Renvoie le compte si l'e-mail et le mot de passe correspondent et que le compte est actif, sinon null.
    /// </summary>
    Task<IdentiteVerifiee?> VerifierAsync(string email, string motDePasse, CancellationToken ct);

    /// <summary>Échoue avec « saisie-invalide » si le mot de passe ne respecte pas les règles.</summary>
    Task<Resultat<Guid>> CreerAsync(string email, string motDePasse, string role, Guid? siteId, CancellationToken ct);

    /// <summary>
    /// Crée le premier directeur d'un centre qui vient d'être ouvert par l'administrateur de la plateforme :
    /// le compte rejoint ce centre-là, pas celui de la personne connectée. Sans le drapeau d'administrateur.
    /// </summary>
    Task<Resultat<Guid>> CreerDirecteurDeCentreAsync(string email, string motDePasse, Guid centreId, CancellationToken ct);

    /// <summary>Crée le compte d'un apprenant (rôle Apprenant), rattaché à son site.</summary>
    Task<Resultat<Guid>> CreerCompteApprenantAsync(string email, string motDePasse, Guid apprenantId, Guid siteId, CancellationToken ct);

    Task<bool> CompteApprenantExisteAsync(Guid apprenantId, CancellationToken ct);

    /// <summary>Tous les comptes, triés par e-mail.</summary>
    Task<IReadOnlyList<CompteDto>> ListerAsync(CancellationToken ct);

    Task<CompteDto?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Active ou désactive le compte. Les jetons déjà distribués ne sont plus acceptés.</summary>
    Task DefinirActifAsync(Guid id, bool actif, CancellationToken ct);

    /// <summary>Change le rôle et le site. Les jetons déjà distribués ne sont plus acceptés.</summary>
    Task ChangerRoleAsync(Guid id, string role, Guid? siteId, CancellationToken ct);

    /// <summary>
    /// Remplace le mot de passe sans demander l'ancien (le directeur, pour un oubli).
    /// Échoue avec « saisie-invalide » si le nouveau ne respecte pas les règles.
    /// </summary>
    Task<Resultat<bool>> ReinitialiserMotDePasseAsync(Guid id, string nouveauMotDePasse, CancellationToken ct);

    /// <summary>
    /// Change son propre mot de passe : l'ancien est exigé. Renvoie le compte avec son nouveau tampon,
    /// pour fabriquer un nouveau jeton (l'ancien n'est plus accepté).
    /// </summary>
    Task<Resultat<IdentiteVerifiee>> ChangerMotDePasseAsync(
        Guid id, string ancienMotDePasse, string nouveauMotDePasse, CancellationToken ct);

    /// <summary>
    /// Vrai si le compte existe, est actif, que le tampon du jeton est encore le bon et que son centre n'est pas suspendu.
    /// </summary>
    Task<bool> JetonEncoreValideAsync(Guid id, string tampon, CancellationToken ct);

    /// <summary>
    /// Le compte qui correspond à un compte Google : d'abord celui qui y est déjà lié, sinon celui qui porte
    /// cet e-mail et n'est lié à aucun compte Google. Null si aucun, ou si le compte est désactivé, bloqué
    /// ou que son centre est suspendu. Ne crée jamais de compte.
    /// </summary>
    Task<IdentiteVerifiee?> TrouverPourGoogleAsync(string sujetGoogle, string email, CancellationToken ct);

    /// <summary>Lie le compte à ce compte Google, s'il ne l'est pas déjà.</summary>
    Task LierGoogleAsync(Guid id, string sujetGoogle, CancellationToken ct);
}

public sealed record Jeton(string Valeur, DateTimeOffset Expiration);

public interface IGenerateurJeton
{
    Jeton Generer(IdentiteVerifiee identite);
}
