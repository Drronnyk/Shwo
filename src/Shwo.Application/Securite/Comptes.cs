using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;

namespace Shwo.Application.Securite;

// J14 : la gestion des comptes du personnel après leur création.
// Chaque changement qui touche aux droits (désactivation, rôle, mot de passe) rend caducs
// les jetons déjà distribués : la personne doit se reconnecter, avec ses nouveaux droits.

/// <param name="DemandeurId">Le directeur qui fait la demande : il ne peut pas se désactiver lui-même.</param>
public sealed record ActivationCompteCommande(Guid CompteId, Guid DemandeurId);

/// <summary>
/// Le directeur désactive le compte d'une personne qui quitte le centre, ou le réactive.
/// Un compte désactivé ne peut plus se connecter, et son jeton en cours est refusé dès la requête suivante.
/// </summary>
public sealed class ChangerActivationCompte(
    IServiceIdentite identite, LimitesDuForfait limites, ILogger<ChangerActivationCompte> journal)
{
    public async Task<Resultat<CompteDto>> DesactiverAsync(ActivationCompteCommande commande, CancellationToken ct = default)
    {
        if (commande.CompteId == commande.DemandeurId)
        {
            // Sinon, un directeur seul pourrait fermer la porte à clé de l'intérieur.
            return Erreur.Conflit("Vous ne pouvez pas désactiver votre propre compte.");
        }

        return await DefinirAsync(commande.CompteId, actif: false, ct);
    }

    public Task<Resultat<CompteDto>> ReactiverAsync(ActivationCompteCommande commande, CancellationToken ct = default) =>
        DefinirAsync(commande.CompteId, actif: true, ct);

    private async Task<Resultat<CompteDto>> DefinirAsync(Guid compteId, bool actif, CancellationToken ct)
    {
        CompteDto? avant = await identite.TrouverAsync(compteId, ct);
        if (avant is null)
        {
            return Erreur.Introuvable("Le compte");
        }

        // Les comptes des apprenants ne sont pas comptés : leur nombre est déjà limité par celui des étudiants.
        if (actif && !avant.Actif && avant.ApprenantId is null
            && await limites.RefusAsync(RessourceForfait.Comptes, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        await identite.DefinirActifAsync(compteId, actif, ct);
        CompteDto compte = (await identite.TrouverAsync(compteId, ct))!;

        journal.LogWarning("Compte {Email} {Action}", compte.Email, actif ? "réactivé" : "désactivé");
        return Resultat<CompteDto>.Succes(compte);
    }
}

public sealed record ChangerRoleCompteCommande(Guid CompteId, string Role, Guid? SiteId, Guid DemandeurId);

/// <summary>
/// Le directeur change le rôle ou le site d'un compte (une secrétaire mutée à Bonapriso, un enseignant
/// devenu secrétaire…). Le jeton en cours est refusé : il porte encore l'ancien rôle et l'ancien site.
/// </summary>
public sealed class ChangerRoleCompte(
    IServiceIdentite identite, ISiteDepot sites, IUniciteEmail unicite, ICentreCourant centreCourant, ILogger<ChangerRoleCompte> journal)
{
    public async Task<Resultat<CompteDto>> ExecuterAsync(ChangerRoleCompteCommande commande, CancellationToken ct = default)
    {
        if (commande.CompteId == commande.DemandeurId)
        {
            // Un directeur qui se rétrograde par erreur ne pourrait plus revenir en arrière.
            return Erreur.Conflit("Vous ne pouvez pas changer votre propre rôle.");
        }

        CompteDto? avant = await identite.TrouverAsync(commande.CompteId, ct);
        if (avant is null)
        {
            return Erreur.Introuvable("Le compte");
        }

        if (avant.Role == Roles.Apprenant)
        {
            // Un compte apprenant est lié à un dossier : en faire un compte du personnel n'aurait pas de sens.
            return Erreur.Conflit("Un compte apprenant ne change pas de rôle.");
        }

        Resultat<RoleEtSite> roleEtSite = await RoleEtSite.ValiderAsync(commande.Role, commande.SiteId, sites, ct);
        if (!roleEtSite.EstSucces)
        {
            return roleEtSite.Erreur!;
        }

        if (roleEtSite.Valeur!.Role == Roles.Directeur && avant.Role != Roles.Directeur
            && await ControleEmail.PourNouveauDirecteurAsync(unicite, avant.Email, centreCourant.CentreId ?? Guid.Empty, ct) is Erreur adresse)
        {
            return adresse;
        }

        await identite.ChangerRoleAsync(commande.CompteId, roleEtSite.Valeur.Role, roleEtSite.Valeur.SiteId, ct);
        CompteDto apres = (await identite.TrouverAsync(commande.CompteId, ct))!;

        journal.LogWarning(
            "Compte {Email} : rôle {AncienRole} → {NouveauRole}, site {AncienSite} → {NouveauSite}",
            apres.Email, avant.Role, apres.Role, avant.SiteId, apres.SiteId);
        return Resultat<CompteDto>.Succes(apres);
    }
}

public sealed record ReinitialiserMotDePasseCommande(Guid CompteId, string NouveauMotDePasse);

/// <summary>
/// Le directeur donne un nouveau mot de passe à une personne qui a oublié le sien.
/// Il le lui transmet de vive voix ; elle le change ensuite elle-même.
/// </summary>
public sealed class ReinitialiserMotDePasse(IServiceIdentite identite, ILogger<ReinitialiserMotDePasse> journal)
{
    public async Task<Resultat<CompteDto>> ExecuterAsync(ReinitialiserMotDePasseCommande commande, CancellationToken ct = default)
    {
        CompteDto? compte = await identite.TrouverAsync(commande.CompteId, ct);
        if (compte is null)
        {
            return Erreur.Introuvable("Le compte");
        }

        Resultat<bool> resultat = await identite.ReinitialiserMotDePasseAsync(commande.CompteId, commande.NouveauMotDePasse ?? string.Empty, ct);
        if (!resultat.EstSucces)
        {
            return resultat.Erreur!;
        }

        // Jamais le mot de passe dans le journal : seulement qui a été réinitialisé.
        journal.LogWarning("Mot de passe réinitialisé pour {Email}", compte.Email);
        return Resultat<CompteDto>.Succes(compte);
    }
}

public sealed record ChangerMonMotDePasseCommande(Guid UtilisateurId, string AncienMotDePasse, string NouveauMotDePasse);

/// <summary>
/// Chacun change son propre mot de passe, en donnant l'ancien. Les autres sessions sont coupées,
/// et la réponse contient un nouveau jeton pour rester connecté sur cet appareil.
/// </summary>
public sealed class ChangerMonMotDePasse(IServiceIdentite identite, IGenerateurJeton generateur, ILogger<ChangerMonMotDePasse> journal)
{
    public async Task<Resultat<Jeton>> ExecuterAsync(ChangerMonMotDePasseCommande commande, CancellationToken ct = default)
    {
        Resultat<IdentiteVerifiee> resultat = await identite.ChangerMotDePasseAsync(
            commande.UtilisateurId, commande.AncienMotDePasse ?? string.Empty, commande.NouveauMotDePasse ?? string.Empty, ct);
        if (!resultat.EstSucces)
        {
            return resultat.Erreur!;
        }

        journal.LogInformation("Mot de passe changé par {Email}", resultat.Valeur!.Utilisateur.Email);
        return Resultat<Jeton>.Succes(generateur.Generer(resultat.Valeur));
    }
}
