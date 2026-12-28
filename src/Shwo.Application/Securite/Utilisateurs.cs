using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;

namespace Shwo.Application.Securite;

/// <param name="CentreId">Le centre choisi, quand la même adresse ouvre plusieurs centres. Null au premier essai.</param>
public sealed record ConnexionCommande(string Email, string MotDePasse, Guid? CentreId = null);

/// <summary>Un centre proposé à qui a un compte dans plusieurs.</summary>
public sealed record CentreAuChoix(Guid Id, string Nom);

/// <summary>
/// L'issue d'une connexion acceptée : un jeton, ou les centres entre lesquels choisir quand la personne a prouvé
/// qu'elle a un compte dans plusieurs. Un jeton n'ouvre jamais qu'un seul centre.
/// </summary>
public sealed record ResultatConnexion(Jeton? Jeton, IReadOnlyList<CentreAuChoix> Centres)
{
    internal static ResultatConnexion Ouvrir(Jeton jeton) => new(jeton, []);

    internal static ResultatConnexion Choisir(IEnumerable<AccesCentre> acces) =>
        new(null, [.. acces.Select(a => new CentreAuChoix(a.Identite.Utilisateur.CentreId!.Value, a.NomCentre)).OrderBy(c => c.Nom)]);
}

/// <summary>Échange un e-mail et un mot de passe contre un jeton JWT.</summary>
public sealed class SeConnecter(IServiceIdentite identite, IGenerateurJeton generateur, ILogger<SeConnecter> journal)
{
    public async Task<Resultat<ResultatConnexion>> ExecuterAsync(ConnexionCommande commande, CancellationToken ct = default)
    {
        IReadOnlyList<AccesCentre> acces = string.IsNullOrWhiteSpace(commande.Email) || string.IsNullOrEmpty(commande.MotDePasse)
            ? []
            : await identite.VerifierAsync(commande.Email.Trim(), commande.MotDePasse, commande.CentreId, ct);

        if (acces.Count == 0)
        {
            // Une série d'échecs sur un même e-mail signale quelqu'un qui essaie de deviner un mot de passe.
            // On journalise l'e-mail tenté, jamais le mot de passe.
            journal.LogWarning("Échec de connexion pour {Email}", commande.Email);

            // Même message dans tous les cas : on ne révèle pas si l'e-mail existe ni si le compte est désactivé.
            return Erreur.NonAutorise("E-mail ou mot de passe incorrect.");
        }

        if (acces.Count > 1)
        {
            return Resultat<ResultatConnexion>.Succes(ResultatConnexion.Choisir(acces));
        }

        IdentiteVerifiee verifiee = acces[0].Identite;
        journal.LogInformation("Connexion de {Email} ({Role})", verifiee.Utilisateur.Email, verifiee.Utilisateur.Role);
        return Resultat<ResultatConnexion>.Succes(ResultatConnexion.Ouvrir(generateur.Generer(verifiee)));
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

        // Une adresse e-mail ne sert qu'une fois dans le centre (et sur Shwo pour un directeur) ; seule la fiche de ce membre la partage.
        string email = (commande.Email ?? string.Empty).Trim();
        if (await ControleEmail.PourCompteAsync(unicite, email, centreCourant.CentreId ?? Guid.Empty, apprenantId: null, role == Roles.Directeur, ct)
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
