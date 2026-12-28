using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Securite;

/// <summary>Ce que la page « Créer mon mot de passe » affiche avant la saisie.</summary>
/// <param name="Email">L'adresse du compte.</param>
/// <param name="PremierDirecteur">Vrai pour le premier directeur d'un centre : la page l'accueille autrement.</param>
/// <param name="Prenom">Celui de la fiche, à confirmer. Null pour le premier directeur, qui n'en a pas.</param>
/// <param name="Nom">Comme le prénom.</param>
public sealed record InvitationDto(string Email, bool PremierDirecteur, string? Prenom = null, string? Nom = null);

/// <summary>Vérifie le lien d'invitation à l'ouverture de la page, pour dire tout de suite s'il a expiré.</summary>
public sealed class VerifierInvitation(IServiceIdentite identite, IMembrePersonnelDepot membres)
{
    public async Task<Resultat<InvitationDto>> ExecuterAsync(string? jeton, CancellationToken ct = default)
    {
        InvitationEnAttente? invitation = string.IsNullOrWhiteSpace(jeton) ? null : await identite.TrouverInvitationAsync(jeton, ct);
        if (invitation is null)
        {
            return AccepterInvitation.LienInvalide;
        }

        MembrePersonnel? membre = invitation.MembrePersonnelId is Guid id ? await membres.TrouverAsync(id, ct) : null;
        return Resultat<InvitationDto>.Succes(
            new InvitationDto(invitation.Email, invitation.MembrePersonnelId is null, membre?.Prenom, membre?.Nom));
    }
}

public sealed record AccepterInvitationCommande(string? Jeton, string? MotDePasse, string? Confirmation, string? Prenom, string? Nom);

/// <summary>
/// La personne invitée donne son prénom et son nom, et choisit son mot de passe.
/// Le lien ne sert qu'une fois : ensuite, elle se connecte normalement.
/// </summary>
/// <remarks>
/// Un membre du personnel n'a qu'un nom dans Shwo, celui de sa fiche : ce qu'il saisit la corrige. Le premier directeur
/// n'a pas de fiche : son nom reste sur son compte.
/// </remarks>
public sealed class AccepterInvitation(IServiceIdentite identite, IMembrePersonnelDepot membres, IUniteDeTravail uniteDeTravail)
{
    /// <summary>La taille des colonnes du compte, pour le prénom comme pour le nom.</summary>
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

        NomPersonne nom = new(SansEspacesEnTrop(commande.Prenom), SansEspacesEnTrop(commande.Nom));
        if ((Verifier(nom.Prenom, "prénom") ?? Verifier(nom.Nom, "nom")
            ?? SaisieMotDePasse.Verifier(commande.MotDePasse, commande.Confirmation)) is Erreur erreur)
        {
            return erreur;
        }

        MembrePersonnel? membre = invitation.MembrePersonnelId is Guid id ? await membres.TrouverAsync(id, ct) : null;
        if (membre is null)
        {
            return await identite.AccepterInvitationAsync(commande.Jeton, commande.MotDePasse!, nom, ct);
        }

        // Le compte et la fiche ensemble : un mot de passe refusé ne change pas le nom.
        return await uniteDeTravail.EnTransactionAsync(
            async () =>
            {
                Resultat<bool> acceptation = await identite.AccepterInvitationAsync(commande.Jeton, commande.MotDePasse!, nom: null, ct);
                if (acceptation.EstSucces)
                {
                    membre.ChangerNom(nom.Prenom, nom.Nom);
                    await uniteDeTravail.SauvegarderAsync(ct);
                }

                return acceptation;
            },
            ct);
    }

    /// <summary>« Awa   Marie » devient « Awa Marie » : ce nom s'affiche tel quel dans l'application.</summary>
    private static string SansEspacesEnTrop(string? texte) =>
        string.Join(' ', (texte ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static Erreur? Verifier(string valeur, string champ) => valeur.Length switch
    {
        0 => Erreur.Invalide($"Saisissez votre {champ}."),
        > LongueurMaxNom => Erreur.Invalide($"Votre {champ} ne peut pas dépasser {LongueurMaxNom} caractères."),
        _ => null,
    };
}
