using Microsoft.AspNetCore.Authorization;
using Shwo.Application.Securite;
using Shwo.Infrastructure.Identite;

namespace Shwo.Api.Common;

/// <summary>
/// Les cinq niveaux d'accès de l'API. Chaque contrôleur déclare celui qu'il exige ;
/// sans déclaration, la politique par défaut exige simplement d'être connecté.
/// </summary>
public static class Politiques
{
    /// <summary>Référentiel, comptes : le directeur seul.</summary>
    public const string Direction = nameof(Direction);

    /// <summary>Apprenants, inscriptions, paiements : directeur et secrétaires.</summary>
    public const string Secretariat = nameof(Secretariat);

    /// <summary>Consultation : tout le personnel, enseignants compris.</summary>
    public const string Lecture = nameof(Lecture);

    /// <summary>L'espace apprenant (US-12) : ses propres données, en lecture seule.</summary>
    public const string EspaceApprenant = nameof(EspaceApprenant);

    /// <summary>
    /// L'administration de la plateforme (ouvrir, suspendre des centres) : le drapeau du compte, porté par le jeton.
    /// Indépendante du rôle : l'administrateur reste par ailleurs Directeur de son centre.
    /// </summary>
    public const string Plateforme = nameof(Plateforme);

    public static AuthorizationBuilder AjouterPolitiquesShwo(this AuthorizationBuilder autorisations) =>
        autorisations
            .AddPolicy(Direction, p => p.RequireRole(Roles.Directeur))
            .AddPolicy(Secretariat, p => p.RequireRole(Roles.Directeur, Roles.Secretaire))
            .AddPolicy(Lecture, p => p.RequireRole(Roles.Directeur, Roles.Secretaire, Roles.Enseignant))
            .AddPolicy(EspaceApprenant, p => p.RequireRole(Roles.Apprenant).RequireClaim("apprenant_id"))
            .AddPolicy(Plateforme, p => p.RequireClaim(GenerateurJeton.RevendicationAdministrateurPlateforme, "true"))
            // Toute route sans [Authorize] ni [AllowAnonymous] exige quand même un utilisateur connecté.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
}
