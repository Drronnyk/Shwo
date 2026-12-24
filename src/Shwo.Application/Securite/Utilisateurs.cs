using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;

namespace Shwo.Application.Securite;

public sealed record ConnexionCommande(string Email, string MotDePasse);

/// <summary>Échange un e-mail et un mot de passe contre un jeton JWT.</summary>
public sealed class SeConnecter(IServiceIdentite identite, IGenerateurJeton generateur, ILogger<SeConnecter> journal)
{
    public async Task<Resultat<Jeton>> ExecuterAsync(ConnexionCommande commande, CancellationToken ct = default)
    {
        IdentiteVerifiee? verifiee = string.IsNullOrWhiteSpace(commande.Email) || string.IsNullOrEmpty(commande.MotDePasse)
            ? null
            : await identite.VerifierAsync(commande.Email.Trim(), commande.MotDePasse, ct);

        if (verifiee is null)
        {
            // Une série d'échecs sur un même e-mail signale quelqu'un qui essaie de deviner un mot de passe.
            // On journalise l'e-mail tenté, jamais le mot de passe.
            journal.LogWarning("Échec de connexion pour {Email}", commande.Email);

            // Même message dans tous les cas : on ne révèle pas si l'e-mail existe ni si le compte est désactivé.
            return Erreur.NonAutorise("E-mail ou mot de passe incorrect.");
        }

        journal.LogInformation("Connexion de {Email} ({Role})", verifiee.Utilisateur.Email, verifiee.Utilisateur.Role);
        return Resultat<Jeton>.Succes(generateur.Generer(verifiee));
    }
}

public sealed record CreerUtilisateurCommande(string Email, string MotDePasse, string Role, Guid? SiteId);

/// <summary>Le directeur crée le compte d'un membre du personnel.</summary>
public sealed class CreerUtilisateur(
    IServiceIdentite identite, ISiteDepot sites, IUniciteEmail unicite, ICentreCourant centreCourant, LimitesDuForfait limites)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerUtilisateurCommande commande, CancellationToken ct = default)
    {
        Resultat<RoleEtSite> roleEtSite = await RoleEtSite.ValiderAsync(commande.Role, commande.SiteId, sites, ct);
        if (!roleEtSite.EstSucces)
        {
            return roleEtSite.Erreur!;
        }

        (string role, Guid? siteId) = roleEtSite.Valeur!;

        // Une adresse e-mail ne sert qu'une fois sur la plateforme ; seule la fiche de ce membre dans ce centre la partage.
        string email = (commande.Email ?? string.Empty).Trim();
        if (await ControleEmail.PourCompteAsync(unicite, email, centreCourant.CentreId ?? Guid.Empty, apprenantId: null, ct)
            is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        if (await limites.RefusAsync(RessourceForfait.Comptes, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        return await identite.CreerAsync(email, commande.MotDePasse, role, siteId, ct);
    }
}

/// <summary>
/// Un rôle connu (casse normalisée) et le site qui va avec : obligatoire et existant pour une secrétaire
/// ou un enseignant, ignoré pour le directeur. Partagé par la création et le changement de rôle.
/// </summary>
internal sealed record RoleEtSite(string Role, Guid? SiteId)
{
    public static async Task<Resultat<RoleEtSite>> ValiderAsync(string? roleDemande, Guid? siteDemande, ISiteDepot sites, CancellationToken ct)
    {
        string? role = Roles.Tous.SingleOrDefault(r => string.Equals(r, roleDemande, StringComparison.OrdinalIgnoreCase));
        if (role is null)
        {
            return Erreur.Invalide($"Le rôle doit être l'un de : {string.Join(", ", Roles.Tous)}.");
        }

        if (!Roles.ExigeUnSite(role))
        {
            return Resultat<RoleEtSite>.Succes(new RoleEtSite(role, null));
        }

        if (siteDemande is null)
        {
            return Erreur.Invalide($"Un compte « {role} » doit être rattaché à un site.");
        }

        Domain.Referentiel.Site? site = await sites.TrouverAsync(siteDemande.Value, ct);
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        if (Sites.SiteFerme.Refus(site, "nouveaux comptes") is Erreur ferme)
        {
            return ferme;
        }

        return Resultat<RoleEtSite>.Succes(new RoleEtSite(role, siteDemande));
    }
}
