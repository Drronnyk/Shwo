using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Application.Securite;

public sealed record ConnexionCommande(string Email, string MotDePasse);

/// <summary>Échange un e-mail et un mot de passe contre un jeton JWT.</summary>
public sealed class SeConnecter(IServiceIdentite identite, IGenerateurJeton generateur, ILogger<SeConnecter> journal)
{
    public async Task<Resultat<Jeton>> ExecuterAsync(ConnexionCommande commande, CancellationToken ct = default)
    {
        UtilisateurConnecte? utilisateur = string.IsNullOrWhiteSpace(commande.Email) || string.IsNullOrEmpty(commande.MotDePasse)
            ? null
            : await identite.VerifierAsync(commande.Email.Trim(), commande.MotDePasse, ct);

        if (utilisateur is null)
        {
            // Une série d'échecs sur un même e-mail signale quelqu'un qui essaie de deviner un mot de passe.
            // On journalise l'e-mail tenté, jamais le mot de passe.
            journal.LogWarning("Échec de connexion pour {Email}", commande.Email);

            // Même message dans tous les cas : on ne révèle pas si l'e-mail existe.
            return Erreur.NonAutorise("E-mail ou mot de passe incorrect.");
        }

        journal.LogInformation("Connexion de {Email} ({Role})", utilisateur.Email, utilisateur.Role);
        return Resultat<Jeton>.Succes(generateur.Generer(utilisateur));
    }
}

public sealed record CreerUtilisateurCommande(string Email, string MotDePasse, string Role, Guid? SiteId);

/// <summary>Le directeur crée le compte d'un membre du personnel.</summary>
public sealed class CreerUtilisateur(IServiceIdentite identite, ISiteDepot sites)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerUtilisateurCommande commande, CancellationToken ct = default)
    {
        string? role = Roles.Tous.SingleOrDefault(r => string.Equals(r, commande.Role, StringComparison.OrdinalIgnoreCase));
        if (role is null)
        {
            return Erreur.Invalide($"Le rôle doit être l'un de : {string.Join(", ", Roles.Tous)}.");
        }

        Guid? siteId = Roles.ExigeUnSite(role) ? commande.SiteId : null;
        if (Roles.ExigeUnSite(role))
        {
            if (siteId is null)
            {
                return Erreur.Invalide($"Un compte « {role} » doit être rattaché à un site.");
            }

            if (await sites.TrouverAsync(siteId.Value, ct) is null)
            {
                return Erreur.Introuvable("Le site");
            }
        }

        string email = (commande.Email ?? string.Empty).Trim();
        if (await identite.EmailExisteAsync(email, ct))
        {
            return Erreur.Conflit($"Un compte existe déjà pour « {email} ».");
        }

        return await identite.CreerAsync(email, commande.MotDePasse, role, siteId, ct);
    }
}
