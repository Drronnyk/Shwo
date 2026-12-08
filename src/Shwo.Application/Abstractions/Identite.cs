namespace Shwo.Application.Abstractions;

/// <summary>Qui est connecté : ce qu'on met dans le jeton et ce que les cas d'usage consultent.</summary>
public sealed record UtilisateurConnecte(Guid Id, string Email, string Role, Guid? SiteId);

/// <summary>
/// Les comptes utilisateurs. L'implémentation (ASP.NET Core Identity) est dans l'Infrastructure :
/// l'Application ne sait pas comment les mots de passe sont hachés ni stockés.
/// </summary>
public interface IServiceIdentite
{
    /// <summary>Renvoie l'utilisateur si l'e-mail et le mot de passe correspondent, sinon null.</summary>
    Task<UtilisateurConnecte?> VerifierAsync(string email, string motDePasse, CancellationToken ct);

    Task<bool> EmailExisteAsync(string email, CancellationToken ct);

    /// <summary>Échoue avec « saisie-invalide » si le mot de passe ne respecte pas les règles.</summary>
    Task<Common.Resultat<Guid>> CreerAsync(string email, string motDePasse, string role, Guid? siteId, CancellationToken ct);
}

public sealed record Jeton(string Valeur, DateTimeOffset Expiration);

public interface IGenerateurJeton
{
    Jeton Generer(UtilisateurConnecte utilisateur);
}
