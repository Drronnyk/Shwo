using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Application.Securite;

/// <param name="JetonGoogle">Le jeton d'identité (« credential ») renvoyé par le bouton Google.</param>
public sealed record ConnexionGoogleCommande(string JetonGoogle);

/// <summary>
/// Échange un jeton d'identité Google contre un jeton Shwo. Google ne fait qu'ouvrir la porte d'un compte
/// Shwo qui existe déjà : il n'en crée jamais. Pour commencer, seuls les directeurs et les secrétaires
/// y ont droit ; l'administrateur de la plateforme, le compte le plus sensible, garde son mot de passe seul.
/// </summary>
public sealed class SeConnecterAvecGoogle(
    IVerificateurGoogle google, IServiceIdentite identite, IGenerateurJeton generateur, ILogger<SeConnecterAvecGoogle> journal)
{
    /// <summary>Les rôles qui peuvent se connecter avec Google.</summary>
    public static readonly IReadOnlyList<string> RolesAutorises = [Roles.Directeur, Roles.Secretaire];

    public async Task<Resultat<Jeton>> ExecuterAsync(ConnexionGoogleCommande commande, CancellationToken ct = default)
    {
        IdentiteGoogle? personne = string.IsNullOrWhiteSpace(commande.JetonGoogle)
            ? null
            : await google.VerifierAsync(commande.JetonGoogle, ct);

        if (personne is null || !personne.EmailVerifie)
        {
            journal.LogWarning("Connexion Google refusée : jeton invalide ou adresse non vérifiée ({Email})", personne?.Email);
            return Erreur.NonAutorise("La connexion avec Google a échoué. Réessayez ou utilisez votre mot de passe.");
        }

        IdentiteVerifiee? verifiee = await identite.TrouverPourGoogleAsync(personne.Sujet, personne.Email, ct);
        if (verifiee is null)
        {
            journal.LogWarning("Connexion Google refusée : aucun compte Shwo actif pour {Email}", personne.Email);
            return Erreur.NonAutorise("Aucun compte Shwo actif ne correspond à ce compte Google.");
        }

        UtilisateurConnecte utilisateur = verifiee.Utilisateur;
        if (!RolesAutorises.Contains(utilisateur.Role) || utilisateur.EstAdministrateurPlateforme)
        {
            // La personne possède bien l'adresse (Google l'a vérifiée) : on peut lui dire quoi faire.
            journal.LogWarning("Connexion Google refusée pour {Email} ({Role}) : non ouverte à ce compte", utilisateur.Email, utilisateur.Role);
            return Erreur.Interdit("La connexion avec Google n'est pas ouverte à votre compte. Utilisez votre mot de passe.");
        }

        await identite.LierGoogleAsync(utilisateur.Id, personne.Sujet, ct);

        journal.LogInformation("Connexion Google de {Email} ({Role})", utilisateur.Email, utilisateur.Role);
        return Resultat<Jeton>.Succes(generateur.Generer(verifiee));
    }
}
