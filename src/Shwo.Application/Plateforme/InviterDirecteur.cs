using System.Net.Mail;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Emails;
using Shwo.Application.Personnel;
using Shwo.Domain.Centres;

namespace Shwo.Application.Plateforme;

/// <summary>Ce que l'administrateur apprend après un renvoi : le centre à jour, et si l'e-mail est bien parti.</summary>
public sealed record InvitationRenvoyee(CentrePlateformeDto Centre, bool EmailEnvoye);

/// <summary>
/// L'invitation du premier directeur d'un centre : un lien pour donner son nom et choisir son mot de passe.
/// Tant qu'il ne l'a pas acceptée, l'administrateur peut la renvoyer, et corriger l'adresse s'il s'est trompé.
/// </summary>
public sealed class InviterDirecteur(
    IPlateformeDepot plateforme,
    IServiceIdentite identite,
    IUniciteEmail unicite,
    IEnvoyeurEmail envoyeur,
    ILiensFront liens,
    TimeProvider horloge)
{
    internal static readonly Erreur AdresseInvalide = Erreur.Invalide("Indiquez une adresse e-mail valide pour le directeur du centre.");

    internal static string Normaliser(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    internal static bool EstValide(string email) =>
        MailAddress.TryCreate(email, out MailAddress? adresse) && adresse.Address == email && adresse.Host.Contains('.');

    /// <summary>Fabrique un nouveau lien, qui éteint le précédent, et l'envoie. Faux si l'e-mail n'est pas parti.</summary>
    internal async Task<bool> EnvoyerAsync(Guid compteId, string email, string nomCentre, CancellationToken ct)
    {
        DateTimeOffset maintenant = horloge.GetUtcNow();
        DateTimeOffset expireLe = maintenant + InviterMembrePersonnel.DureeInvitation;
        string jeton = await identite.PreparerInvitationAsync(compteId, maintenant, expireLe, ct);
        return await envoyeur.EnvoyerAsync(
            ModelesEmail.InvitationDirecteur(email, nomCentre, liens.CreerMotDePasse(jeton), expireLe), ct);
    }

    public async Task<Resultat<InvitationRenvoyee>> RenvoyerAsync(Guid centreId, string? emailSaisi, CancellationToken ct = default)
    {
        Centre? centre = await plateforme.TrouverCentreAsync(centreId, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        if (!centre.Actif)
        {
            return Erreur.Conflit("Ce centre est bloqué : débloquez-le avant de renvoyer l'invitation.");
        }

        DirecteurInvite? directeur = await identite.TrouverDirecteurInviteAsync(centreId, ct);
        if (directeur is null)
        {
            return Erreur.Conflit("Le directeur de ce centre a déjà activé son compte : il n'y a pas d'invitation à envoyer.");
        }

        string email = Normaliser(emailSaisi);
        if (!EstValide(email))
        {
            return AdresseInvalide;
        }

        if (!string.Equals(directeur.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            if (await ControleEmail.PourCompteAsync(unicite, email, centreId, apprenantId: null, estDirecteur: true, ct) is Erreur dejaUtilisee)
            {
                return dejaUtilisee;
            }

            if (await identite.ChangerEmailAsync(directeur.Id, email, ct) is { EstSucces: false } changement)
            {
                return changement.Erreur!;
            }
        }

        bool envoye = await EnvoyerAsync(directeur.Id, email, centre.Nom, ct);
        CentrePlateformeDto apres = (await plateforme.ListerCentresAsync(horloge.AujourdHui(), ct)).Single(c => c.Id == centreId);
        return Resultat<InvitationRenvoyee>.Succes(new InvitationRenvoyee(apres, envoye));
    }
}
