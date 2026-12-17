using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Application.Securite;

/// <summary>Ce que la page « Créer mon mot de passe » affiche avant la saisie : l'adresse du compte.</summary>
public sealed record InvitationDto(string Email);

/// <summary>Vérifie le lien d'invitation à l'ouverture de la page, pour dire tout de suite s'il a expiré.</summary>
public sealed class VerifierInvitation(IServiceIdentite identite)
{
    public async Task<Resultat<InvitationDto>> ExecuterAsync(string? jeton, CancellationToken ct = default)
    {
        string? email = string.IsNullOrWhiteSpace(jeton) ? null : await identite.EmailInvitationAsync(jeton, ct);
        return email is null ? AccepterInvitation.LienInvalide : Resultat<InvitationDto>.Succes(new InvitationDto(email));
    }
}

public sealed record AccepterInvitationCommande(string? Jeton, string? MotDePasse, string? Confirmation);

/// <summary>
/// Le membre invité choisit son mot de passe. Le lien ne sert qu'une fois : ensuite, il se connecte normalement.
/// </summary>
public sealed class AccepterInvitation(IServiceIdentite identite)
{
    /// <summary>Même message pour un lien inconnu, expiré ou déjà utilisé : on ne dit pas lequel.</summary>
    internal static readonly Erreur LienInvalide = Erreur.Invalide(
        "Ce lien d'invitation n'est plus valable. Demandez au directeur de vous renvoyer une invitation.");

    public async Task<Resultat<bool>> ExecuterAsync(AccepterInvitationCommande commande, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(commande.Jeton))
        {
            return LienInvalide;
        }

        if (string.IsNullOrEmpty(commande.MotDePasse))
        {
            return Erreur.Invalide("Saisissez votre nouveau mot de passe.");
        }

        if (commande.MotDePasse != commande.Confirmation)
        {
            return Erreur.Invalide("Les deux mots de passe ne sont pas identiques.");
        }

        return await identite.AccepterInvitationAsync(commande.Jeton, commande.MotDePasse, ct);
    }
}
