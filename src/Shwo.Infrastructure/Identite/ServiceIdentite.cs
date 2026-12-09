using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Infrastructure.Identite;

/// <remarks>
/// La révocation des jetons repose sur le SecurityStamp d'Identity : une valeur aléatoire, renouvelée
/// à chaque changement de droits. Le jeton la contient ; l'API la compare à chaque requête.
/// </remarks>
internal sealed class ServiceIdentite(
    UserManager<Utilisateur> utilisateurs,
    RoleManager<IdentityRole<Guid>> roles) : IServiceIdentite
{
    public async Task<IdentiteVerifiee?> VerifierAsync(string email, string motDePasse, CancellationToken ct)
    {
        Utilisateur? utilisateur = await utilisateurs.FindByEmailAsync(email);
        if (utilisateur is null || !utilisateur.Actif || await utilisateurs.IsLockedOutAsync(utilisateur))
        {
            return null;
        }

        if (!await utilisateurs.CheckPasswordAsync(utilisateur, motDePasse))
        {
            // Compte les échecs : au 5e, Identity bloque le compte pendant 15 minutes.
            await utilisateurs.AccessFailedAsync(utilisateur);
            return null;
        }

        await utilisateurs.ResetAccessFailedCountAsync(utilisateur);
        return await IdentiteAsync(utilisateur);
    }

    public async Task<bool> EmailExisteAsync(string email, CancellationToken ct) =>
        await utilisateurs.FindByEmailAsync(email) is not null;

    public Task<Resultat<Guid>> CreerAsync(string email, string motDePasse, string role, Guid? siteId, CancellationToken ct) =>
        CreerAvecRoleAsync(email, motDePasse, role, siteId, apprenantId: null);

    public Task<Resultat<Guid>> CreerCompteApprenantAsync(string email, string motDePasse, Guid apprenantId, Guid siteId, CancellationToken ct) =>
        CreerAvecRoleAsync(email, motDePasse, Application.Securite.Roles.Apprenant, siteId, apprenantId);

    public async Task<bool> CompteApprenantExisteAsync(Guid apprenantId, CancellationToken ct) =>
        await utilisateurs.Users.AnyAsync(u => u.ApprenantId == apprenantId, ct);

    private async Task<Resultat<Guid>> CreerAvecRoleAsync(string email, string motDePasse, string role, Guid? siteId, Guid? apprenantId)
    {
        await CreerRoleSiBesoinAsync(role);

        Utilisateur utilisateur = new()
        {
            Id = Guid.CreateVersion7(), UserName = email, Email = email, SiteId = siteId, ApprenantId = apprenantId,
        };

        IdentityResult creation = await utilisateurs.CreateAsync(utilisateur, motDePasse ?? string.Empty);
        if (!creation.Succeeded)
        {
            return Erreur.Invalide(Messages(creation));
        }

        await utilisateurs.AddToRoleAsync(utilisateur, role);
        return Resultat<Guid>.Succes(utilisateur.Id);
    }

    public async Task<IReadOnlyList<CompteDto>> ListerAsync(CancellationToken ct)
    {
        // Une requête pour les comptes, puis une par compte pour son rôle : le personnel d'un centre
        // compte quelques dizaines de personnes, la simplicité l'emporte sur une jointure à la main.
        List<Utilisateur> lignes = await utilisateurs.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync(ct);

        List<CompteDto> comptes = [];
        foreach (Utilisateur utilisateur in lignes)
        {
            comptes.Add(await VersDtoAsync(utilisateur));
        }

        return comptes;
    }

    public async Task<CompteDto?> TrouverAsync(Guid id, CancellationToken ct)
    {
        Utilisateur? utilisateur = await utilisateurs.FindByIdAsync(id.ToString());
        return utilisateur is null ? null : await VersDtoAsync(utilisateur);
    }

    public async Task DefinirActifAsync(Guid id, bool actif, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);
        utilisateur.Actif = actif;
        await utilisateurs.UpdateAsync(utilisateur);
        await utilisateurs.UpdateSecurityStampAsync(utilisateur);
    }

    public async Task ChangerRoleAsync(Guid id, string role, Guid? siteId, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);
        await CreerRoleSiBesoinAsync(role);

        IList<string> anciens = await utilisateurs.GetRolesAsync(utilisateur);
        await utilisateurs.RemoveFromRolesAsync(utilisateur, anciens);
        await utilisateurs.AddToRoleAsync(utilisateur, role);

        utilisateur.SiteId = siteId;
        await utilisateurs.UpdateAsync(utilisateur);
        await utilisateurs.UpdateSecurityStampAsync(utilisateur);
    }

    public async Task<Resultat<bool>> ReinitialiserMotDePasseAsync(Guid id, string nouveauMotDePasse, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);

        // On vérifie d'abord les règles (longueur, majuscule…), puis on remplace le hachage.
        // Le jeton de réinitialisation d'Identity est fait pour un lien envoyé par e-mail : inutile ici,
        // le directeur est déjà authentifié.
        List<IdentityError> erreurs = [];
        foreach (IPasswordValidator<Utilisateur> validateur in utilisateurs.PasswordValidators)
        {
            IdentityResult verification = await validateur.ValidateAsync(utilisateurs, utilisateur, nouveauMotDePasse);
            erreurs.AddRange(verification.Errors);
        }

        if (erreurs.Count > 0)
        {
            return Erreur.Invalide(Messages(IdentityResult.Failed([.. erreurs])));
        }

        utilisateur.PasswordHash = utilisateurs.PasswordHasher.HashPassword(utilisateur, nouveauMotDePasse);
        await utilisateurs.UpdateSecurityStampAsync(utilisateur); // enregistre aussi le hachage

        // Un compte bloqué après 5 échecs est débloqué : c'est souvent pour ça qu'on appelle le directeur.
        await utilisateurs.SetLockoutEndDateAsync(utilisateur, null);
        await utilisateurs.ResetAccessFailedCountAsync(utilisateur);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<IdentiteVerifiee>> ChangerMotDePasseAsync(
        Guid id, string ancienMotDePasse, string nouveauMotDePasse, CancellationToken ct)
    {
        Utilisateur? utilisateur = await utilisateurs.FindByIdAsync(id.ToString());
        if (utilisateur is null || !utilisateur.Actif)
        {
            return Erreur.NonAutorise("Compte introuvable ou désactivé.");
        }

        if (!await utilisateurs.CheckPasswordAsync(utilisateur, ancienMotDePasse))
        {
            return Erreur.Invalide("Le mot de passe actuel est incorrect.");
        }

        // ChangePasswordAsync renouvelle aussi le SecurityStamp : les autres sessions sont coupées.
        IdentityResult resultat = await utilisateurs.ChangePasswordAsync(utilisateur, ancienMotDePasse, nouveauMotDePasse);
        if (!resultat.Succeeded)
        {
            return Erreur.Invalide(Messages(resultat));
        }

        return Resultat<IdentiteVerifiee>.Succes(await IdentiteAsync(utilisateur));
    }

    public async Task<bool> JetonEncoreValideAsync(Guid id, string tampon, CancellationToken ct)
    {
        // Lecture légère, sans charger le compte entier : appelée à chaque requête authentifiée.
        return await utilisateurs.Users
            .AnyAsync(u => u.Id == id && u.Actif && u.SecurityStamp == tampon, ct);
    }

    /// <summary>
    /// Au tout premier démarrage, la base n'a aucun compte : personne ne pourrait se connecter.
    /// On crée alors le directeur décrit dans la configuration (jamais dans Git).
    /// </summary>
    public async Task<bool> CreerPremierDirecteurSiBesoinAsync(string? email, string? motDePasse, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(motDePasse) || await utilisateurs.Users.AnyAsync(ct))
        {
            return false;
        }

        Resultat<Guid> resultat = await CreerAsync(email.Trim(), motDePasse, Application.Securite.Roles.Directeur, null, ct);
        return resultat.EstSucces
            ? true
            : throw new InvalidOperationException($"Impossible de créer le premier directeur : {resultat.Erreur!.Message}");
    }

    private async Task<Utilisateur> TrouverOuEchouerAsync(Guid id) =>
        await utilisateurs.FindByIdAsync(id.ToString())
        ?? throw new InvalidOperationException($"Le compte {id} n'existe pas : le cas d'usage aurait dû le vérifier.");

    private async Task CreerRoleSiBesoinAsync(string role)
    {
        if (!await roles.RoleExistsAsync(role))
        {
            await roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.CreateVersion7() });
        }
    }

    private async Task<IdentiteVerifiee> IdentiteAsync(Utilisateur utilisateur)
    {
        string role = (await utilisateurs.GetRolesAsync(utilisateur)).Single();
        string tampon = await utilisateurs.GetSecurityStampAsync(utilisateur);
        return new IdentiteVerifiee(
            new UtilisateurConnecte(utilisateur.Id, utilisateur.Email!, role, utilisateur.SiteId, utilisateur.ApprenantId), tampon);
    }

    private async Task<CompteDto> VersDtoAsync(Utilisateur utilisateur)
    {
        string role = (await utilisateurs.GetRolesAsync(utilisateur)).SingleOrDefault() ?? string.Empty;
        return new CompteDto(utilisateur.Id, utilisateur.Email!, role, utilisateur.SiteId, utilisateur.Actif, utilisateur.ApprenantId);
    }

    private static string Messages(IdentityResult resultat) => string.Join(" ", resultat.Errors.Select(e => e.Description));
}
