using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Application.Securite;

/// <summary>Ce que la page « Créer mon mot de passe » affiche avant la saisie.</summary>
/// <param name="Email">L'adresse du compte.</param>
/// <param name="NomDemande">Vrai pour le premier directeur d'un centre : la page lui demande aussi son nom.</param>
public sealed record InvitationDto(string Email, bool NomDemande);

/// <summary>Vérifie le lien d'invitation à l'ouverture de la page, pour dire tout de suite s'il a expiré.</summary>
public sealed class VerifierInvitation(IServiceIdentite identite)
{
    public async Task<Resultat<InvitationDto>> ExecuterAsync(string? jeton, CancellationToken ct = default)
    {
        InvitationEnAttente? invitation = string.IsNullOrWhiteSpace(jeton) ? null : await identite.TrouverInvitationAsync(jeton, ct);
        return invitation is null
            ? AccepterInvitation.LienInvalide
            : Resultat<InvitationDto>.Succes(new InvitationDto(invitation.Email, invitation.NomDemande));
    }
}

/// <param name="Nom">Obligatoire quand l'invitation le demande, ignoré sinon : un membre du personnel a déjà sa fiche.</param>
public sealed record AccepterInvitationCommande(string? Jeton, string? MotDePasse, string? Confirmation, string? Nom = null);

/// <summary>
/// La personne invitée choisit son mot de passe et, pour le premier directeur d'un centre, donne son nom.
/// Le lien ne sert qu'une fois : ensuite, elle se connecte normalement.
/// </summary>
public sealed class AccepterInvitation(IServiceIdentite identite)
{
    /// <summary>La taille de la colonne : assez pour un nom complet, sans déborder de l'en-tête.</summary>
    public const int LongueurMaxNom = 80;

    /// <summary>Même message pour un lien inconnu, expiré ou déjà utilisé : on ne dit pas lequel.</summary>
    internal static readonly Erreur LienInvalide = Erreur.Invalide(
        "Ce lien d'invitation n'est plus valable. Une nouvelle invitation est nécessaire pour activer le compte.");

    public async Task<Resultat<bool>> ExecuterAsync(AccepterInvitationCommande commande, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(commande.Jeton)
            || await identite.TrouverInvitationAsync(commande.Jeton, ct) is not InvitationEnAttente invitation)
        {
            return LienInvalide;
        }

        string? nom = null;
        if (invitation.NomDemande)
        {
            // « Awa   Ndongo » devient « Awa Ndongo » : ce nom s'affiche tel quel dans l'application.
            nom = string.Join(' ', (commande.Nom ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            if (nom.Length == 0)
            {
                return Erreur.Invalide("Saisissez votre nom.");
            }

            if (nom.Length > LongueurMaxNom)
            {
                return Erreur.Invalide($"Votre nom ne peut pas dépasser {LongueurMaxNom} caractères.");
            }
        }

        if (SaisieMotDePasse.Verifier(commande.MotDePasse, commande.Confirmation) is Erreur erreur)
        {
            return erreur;
        }

        return await identite.AccepterInvitationAsync(commande.Jeton, commande.MotDePasse!, nom, ct);
    }
}
