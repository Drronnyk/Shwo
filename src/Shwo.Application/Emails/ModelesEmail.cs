using System.Globalization;
using System.Net;
using Shwo.Application.Abstractions;

namespace Shwo.Application.Emails;

/// <summary>
/// Le texte des e-mails envoyés par Shwo. Chacun existe en HTML (mis en forme aux couleurs de Shwo) et en texte brut.
/// Les noms saisis dans Shwo sont échappés avant d'entrer dans le HTML.
/// </summary>
public static class ModelesEmail
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>L'invitation d'un membre du personnel à créer son mot de passe.</summary>
    public static MessageEmail Invitation(string destinataire, string prenom, string centre, string lien, DateTimeOffset expireLe)
    {
        string echeance = expireLe.ToString("dddd d MMMM 'à' HH'h'mm", Francais) + " (UTC)";

        string texte = $"""
            Bonjour {prenom},

            {centre} vous a créé un compte sur Shwo.
            Pour l'activer, choisissez votre mot de passe en ouvrant ce lien :

            {lien}

            Ce lien ne sert qu'une fois et reste valable jusqu'au {echeance}.
            Si vous n'attendiez pas cette invitation, ignorez simplement ce message.

            L'équipe Shwo
            """;

        string html = $"""
            <!DOCTYPE html>
            <html lang="fr">
            <body style="margin:0;padding:24px;background:#f7f5fd;font-family:Arial,Helvetica,sans-serif;color:#1c1236;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;">
                <tr><td style="padding:32px;">
                  <p style="margin:0 0 24px;font-size:20px;font-weight:bold;color:#6439d2;">Shwo</p>
                  <p style="margin:0 0 16px;">Bonjour {E(prenom)},</p>
                  <p style="margin:0 0 16px;"><strong>{E(centre)}</strong> vous a créé un compte sur Shwo. Pour l'activer, choisissez votre mot de passe.</p>
                  <p style="margin:24px 0;">
                    <a href="{E(lien)}" style="display:inline-block;padding:12px 24px;background:#6439d2;color:#ffffff;text-decoration:none;border-radius:8px;font-weight:bold;">Créer mon mot de passe</a>
                  </p>
                  <p style="margin:0 0 16px;font-size:14px;color:#5b5370;">Ce lien ne sert qu'une fois et reste valable jusqu'au {E(echeance)}.</p>
                  <p style="margin:0;font-size:14px;color:#5b5370;">Si vous n'attendiez pas cette invitation, ignorez simplement ce message.</p>
                </td></tr>
              </table>
            </body>
            </html>
            """;

        return new MessageEmail(destinataire, "Créez votre mot de passe Shwo", html, texte);
    }

    private static string E(string texte) => WebUtility.HtmlEncode(texte);
}
