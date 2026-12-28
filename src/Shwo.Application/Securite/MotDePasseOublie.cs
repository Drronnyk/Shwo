using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Emails;

namespace Shwo.Application.Securite;

/// <summary>
/// « Mot de passe oublié » : envoie un lien de réinitialisation par compte de cette adresse (un par centre).
/// Ne renvoie rien à l'appelant : dire si l'adresse existe permettrait à n'importe qui de découvrir les comptes.
/// </summary>
public sealed class DemanderReinitialisation(
    IServiceIdentite identite,
    IEnvoyeurEmail envoyeur,
    ILiensFront liens,
    TimeProvider horloge,
    ILogger<DemanderReinitialisation> journal)
{
    /// <summary>Une heure : la personne attend l'e-mail devant son écran, contrairement à une invitation.</summary>
    public static readonly TimeSpan DureeLien = TimeSpan.FromHours(1);

    /// <summary>Empêche de remplir la boîte mail de quelqu'un en répétant la demande à sa place.</summary>
    public static readonly TimeSpan DelaiEntreDeuxEnvois = TimeSpan.FromMinutes(2);

    public async Task ExecuterAsync(string email, CancellationToken ct = default)
    {
        DateTimeOffset maintenant = horloge.GetUtcNow();
        IReadOnlyList<DemandeReinitialisation> demandes = await identite.PreparerReinitialisationAsync(
            email.Trim(), maintenant, maintenant + DureeLien, maintenant - DelaiEntreDeuxEnvois, ct);
        if (demandes.Count == 0)
        {
            journal.LogInformation("Mot de passe oublié : pas de lien envoyé (aucun compte utilisable, ou lien envoyé à l'instant)");
            return;
        }

        foreach (DemandeReinitialisation demande in demandes)
        {
            bool envoye = await envoyeur.EnvoyerAsync(
                ModelesEmail.Reinitialisation(demande.Email, liens.ReinitialiserMotDePasse(demande.Jeton), demande.NomCentre), ct);
            if (envoye)
            {
                journal.LogInformation("Lien de réinitialisation envoyé à {Email}", demande.Email);
            }
            else
            {
                journal.LogWarning("Le lien de réinitialisation pour {Email} n'est pas parti", demande.Email);
            }
        }
    }
}

/// <summary>Ce que la page « Choisir un nouveau mot de passe » affiche avant la saisie : l'adresse du compte.</summary>
public sealed record LienReinitialisationDto(string Email);

/// <summary>Vérifie le lien à l'ouverture de la page, pour dire tout de suite s'il a expiré.</summary>
public sealed class VerifierReinitialisation(IServiceIdentite identite)
{
    public async Task<Resultat<LienReinitialisationDto>> ExecuterAsync(string? jeton, CancellationToken ct = default)
    {
        string? email = string.IsNullOrWhiteSpace(jeton) ? null : await identite.EmailReinitialisationAsync(jeton, ct);
        return email is null
            ? ReinitialiserParLien.LienInvalide
            : Resultat<LienReinitialisationDto>.Succes(new LienReinitialisationDto(email));
    }
}

public sealed record ReinitialiserParLienCommande(string? Jeton, string? MotDePasse, string? Confirmation);

/// <summary>
/// La personne choisit son nouveau mot de passe depuis le lien reçu. Le lien ne sert qu'une fois,
/// et les sessions ouvertes avec l'ancien mot de passe sont coupées.
/// </summary>
public sealed class ReinitialiserParLien(IServiceIdentite identite, ILogger<ReinitialiserParLien> journal)
{
    /// <summary>Même message pour un lien inconnu, expiré ou déjà utilisé : on ne dit pas lequel.</summary>
    public static readonly Erreur LienInvalide = Erreur.Invalide(
        "Ce lien n'est plus valable. Demandez un nouveau lien depuis la page « Mot de passe oublié ».");

    public async Task<Resultat<bool>> ExecuterAsync(ReinitialiserParLienCommande commande, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(commande.Jeton))
        {
            return LienInvalide;
        }

        if (SaisieMotDePasse.Verifier(commande.MotDePasse, commande.Confirmation) is Erreur erreur)
        {
            return erreur;
        }

        Resultat<string> resultat = await identite.ReinitialiserParLienAsync(commande.Jeton, commande.MotDePasse!, ct);
        if (!resultat.EstSucces)
        {
            return resultat.Erreur!;
        }

        journal.LogWarning("Mot de passe réinitialisé par lien pour {Email}", resultat.Valeur);
        return Resultat<bool>.Succes(true);
    }
}

/// <summary>
/// Le contrôle commun aux pages où l'on choisit un mot de passe avec une confirmation (invitation, oubli).
/// Les règles du mot de passe lui-même (longueur, majuscule…) restent dans Identity.
/// </summary>
internal static class SaisieMotDePasse
{
    public static Erreur? Verifier(string? motDePasse, string? confirmation)
    {
        if (string.IsNullOrEmpty(motDePasse))
        {
            return Erreur.Invalide("Saisissez votre nouveau mot de passe.");
        }

        return motDePasse == confirmation ? null : Erreur.Invalide("Les deux mots de passe ne sont pas identiques.");
    }
}
