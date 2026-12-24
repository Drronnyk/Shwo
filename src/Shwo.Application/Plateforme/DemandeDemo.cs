using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Emails;

namespace Shwo.Application.Plateforme;

/// <param name="Email">L'adresse laissée sur la page d'accueil publique, à qui répondre.</param>
public sealed record DemanderDemoCommande(string? Email);

/// <summary>
/// Un visiteur de la page d'accueil publique demande une démo : l'équipe de la plateforme (les administrateurs actifs)
/// reçoit un e-mail, et sa réponse part directement au visiteur.
/// </summary>
/// <remarks>
/// Rien n'est gardé en base. L'e-mail est donc la seule trace de la demande : s'il ne part vers personne,
/// le visiteur le sait et peut réessayer, au lieu d'attendre une réponse qui ne viendra pas.
/// </remarks>
public sealed class DemanderDemo(IPlateformeDepot plateforme, IEnvoyeurEmail envoyeur, ILogger<DemanderDemo> journal)
{
    // La longueur maximale d'une adresse e-mail.
    private const int LongueurMax = 254;

    public async Task<Resultat<bool>> ExecuterAsync(DemanderDemoCommande commande, CancellationToken ct = default)
    {
        string email = (commande.Email ?? string.Empty).Trim().ToLowerInvariant();
        if (email.Length > LongueurMax
            || !MailAddress.TryCreate(email, out MailAddress? adresse) || adresse.Address != email || !adresse.Host.Contains('.'))
        {
            return Erreur.Invalide("Cette adresse e-mail n'est pas valide.");
        }

        int envoyes = 0;
        foreach (string administrateur in await plateforme.ListerEmailsAdministrateursAsync(ct))
        {
            if (await envoyeur.EnvoyerAsync(ModelesEmail.DemandeDemo(administrateur, email), ct))
            {
                envoyes++;
            }
        }

        if (envoyes == 0)
        {
            journal.LogError("Une demande de démo n'a pu être transmise à aucun administrateur de la plateforme");
            return Erreur.Invalide("Votre demande n'a pas pu être envoyée. Réessayez dans quelques minutes.");
        }

        return Resultat<bool>.Succes(true);
    }
}
