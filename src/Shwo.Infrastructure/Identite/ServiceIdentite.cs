using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Infrastructure.Identite;

internal sealed class ServiceIdentite(
    UserManager<Utilisateur> utilisateurs,
    RoleManager<IdentityRole<Guid>> roles) : IServiceIdentite
{
    public async Task<UtilisateurConnecte?> VerifierAsync(string email, string motDePasse, CancellationToken ct)
    {
        Utilisateur? utilisateur = await utilisateurs.FindByEmailAsync(email);
        if (utilisateur is null || await utilisateurs.IsLockedOutAsync(utilisateur))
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

        string role = (await utilisateurs.GetRolesAsync(utilisateur)).Single();
        return new UtilisateurConnecte(utilisateur.Id, utilisateur.Email!, role, utilisateur.SiteId);
    }

    public async Task<bool> EmailExisteAsync(string email, CancellationToken ct) =>
        await utilisateurs.FindByEmailAsync(email) is not null;

    public async Task<Resultat<Guid>> CreerAsync(string email, string motDePasse, string role, Guid? siteId, CancellationToken ct)
    {
        if (!await roles.RoleExistsAsync(role))
        {
            await roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.CreateVersion7() });
        }

        Utilisateur utilisateur = new() { Id = Guid.CreateVersion7(), UserName = email, Email = email, SiteId = siteId };

        IdentityResult creation = await utilisateurs.CreateAsync(utilisateur, motDePasse ?? string.Empty);
        if (!creation.Succeeded)
        {
            return Erreur.Invalide(string.Join(" ", creation.Errors.Select(e => e.Description)));
        }

        await utilisateurs.AddToRoleAsync(utilisateur, role);
        return Resultat<Guid>.Succes(utilisateur.Id);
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
}
