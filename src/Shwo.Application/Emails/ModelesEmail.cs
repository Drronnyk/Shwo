using System.Globalization;
using System.Net;
using Shwo.Application.Abstractions;
using Shwo.Application.Plateforme;
using Shwo.Application.Recus;
using Shwo.Domain.Plateforme;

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

        string html = Html(
            $"""
            <p style="margin:0 0 16px;">Bonjour {E(prenom)},</p>
            <p style="margin:0 0 16px;"><strong>{E(centre)}</strong> vous a créé un compte sur Shwo. Pour l'activer, choisissez votre mot de passe.</p>
            """,
            "Créer mon mot de passe",
            lien,
            $"Ce lien ne sert qu'une fois et reste valable jusqu'au {echeance}.",
            "Si vous n'attendiez pas cette invitation, ignorez simplement ce message.");

        return new MessageEmail(destinataire, "Créez votre mot de passe Shwo", html, texte);
    }

    /// <summary>L'invitation du premier directeur d'un centre qui vient d'ouvrir : on ne connaît pas encore son nom.</summary>
    public static MessageEmail InvitationDirecteur(string destinataire, string centre, string lien, DateTimeOffset expireLe)
    {
        string echeance = expireLe.ToString("dddd d MMMM 'à' HH'h'mm", Francais) + " (UTC)";

        string texte = $"""
            Bonjour,

            {centre} est ouvert sur Shwo et vous en êtes le directeur ou la directrice.
            Pour activer votre compte, indiquez votre nom et choisissez votre mot de passe en ouvrant ce lien :

            {lien}

            Ce lien ne sert qu'une fois et reste valable jusqu'au {echeance}.
            Si vous n'attendiez pas cette invitation, ignorez simplement ce message.

            L'équipe Shwo
            """;

        string html = Html(
            $"""
            <p style="margin:0 0 16px;">Bonjour,</p>
            <p style="margin:0 0 16px;"><strong>{E(centre)}</strong> est ouvert sur Shwo et vous en êtes le directeur ou la directrice. Pour activer votre compte, indiquez votre nom et choisissez votre mot de passe.</p>
            """,
            "Activer mon compte",
            lien,
            $"Ce lien ne sert qu'une fois et reste valable jusqu'au {echeance}.",
            "Si vous n'attendiez pas cette invitation, ignorez simplement ce message.");

        return new MessageEmail(destinataire, $"Activez votre compte Shwo pour {centre}", html, texte);
    }

    /// <summary>Le lien « mot de passe oublié », pour choisir un nouveau mot de passe.</summary>
    /// <param name="centre">Le centre du compte : la même adresse peut en avoir un dans plusieurs.</param>
    public static MessageEmail Reinitialisation(string destinataire, string lien, string centre)
    {
        const string validite = "Ce lien ne sert qu'une fois et reste valable une heure.";
        const string sinon = "Si vous n'avez rien demandé, ignorez ce message : votre mot de passe actuel reste valable.";

        string texte = $"""
            Bonjour,

            Vous avez demandé à changer le mot de passe de votre compte Shwo pour {centre}.
            Choisissez-en un nouveau en ouvrant ce lien :

            {lien}

            {validite}
            {sinon}

            L'équipe Shwo
            """;

        string html = Html(
            $"""
            <p style="margin:0 0 16px;">Bonjour,</p>
            <p style="margin:0 0 16px;">Vous avez demandé à changer le mot de passe de votre compte Shwo pour <strong>{E(centre)}</strong>. Choisissez-en un nouveau.</p>
            """,
            "Choisir un nouveau mot de passe",
            lien,
            validite,
            sinon);

        return new MessageEmail(destinataire, $"Choisissez un nouveau mot de passe Shwo pour {centre}", html, texte);
    }

    /// <summary>La relance d'un apprenant, au nom de son centre. Le message est du texte simple, relu par la personne qui l'envoie.</summary>
    public static MessageEmail Relance(string destinataire, string objet, string message, string centre, string? emailCentre)
    {
        string corps = E(message).ReplaceLineEndings("<br>");
        string html = $"""
            <!DOCTYPE html>
            <html lang="fr">
            <body style="margin:0;padding:24px;background:#f7f5fd;font-family:Arial,Helvetica,sans-serif;color:#1c1236;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;">
                <tr><td style="padding:32px;">
                  <p style="margin:0 0 24px;font-size:20px;font-weight:bold;color:#6439d2;">{E(centre)}</p>
                  <p style="margin:0;line-height:1.5;">{corps}</p>
                </td></tr>
              </table>
            </body>
            </html>
            """;

        return new MessageEmail(destinataire, objet, html, message, emailCentre, centre);
    }

    /// <summary>Une demande de démo laissée sur la page d'accueil publique. Répondre à l'e-mail écrit au visiteur.</summary>
    public static MessageEmail DemandeDemo(string destinataire, string emailVisiteur)
    {
        string texte = $"""
            Bonjour,

            Une personne demande une démo de Shwo depuis la page d'accueil.
            Son adresse : {emailVisiteur}

            Répondez à cet e-mail pour lui écrire.
            """;

        string html = $"""
            <!DOCTYPE html>
            <html lang="fr">
            <body style="margin:0;padding:24px;background:#f7f5fd;font-family:Arial,Helvetica,sans-serif;color:#1c1236;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;">
                <tr><td style="padding:32px;">
                  <p style="margin:0 0 24px;font-size:20px;font-weight:bold;color:#6439d2;">Shwo</p>
                  <p style="margin:0 0 16px;">Une personne demande une démo de Shwo depuis la page d'accueil.</p>
                  <p style="margin:0 0 16px;">Son adresse : <strong>{E(emailVisiteur)}</strong></p>
                  <p style="margin:0;font-size:14px;color:#5b5370;">Répondez à cet e-mail pour lui écrire.</p>
                </td></tr>
              </table>
            </body>
            </html>
            """;

        return new MessageEmail(destinataire, "Nouvelle demande de démo", html, texte, ReponseA: emailVisiteur);
    }

    /// <summary>Le rappel envoyé au directeur avant l'échéance de l'abonnement de son centre.</summary>
    /// <param name="facture">Null : un forfait sans prix, que l'administrateur renouvelle lui-même.</param>
    /// <param name="consignes">Comment payer. Null : on invite à répondre à l'e-mail.</param>
    public static MessageEmail FinAbonnement(
        string destinataire, string centre, AbonnementDto abonnement, Facture? facture = null, string? consignes = null)
    {
        string fin = abonnement.Fin.EnFrancais();
        string quand = abonnement.JoursRestants == 1 ? "demain" : $"dans {abonnement.JoursRestants} jours";
        const string suite = "Sans renouvellement, l'accès à Shwo sera bloqué ce jour-là pour toute votre équipe, sur tous vos sites. "
            + "Vos données resteront conservées.";
        string action = facture is null
            ? "Pour renouveler, répondez simplement à cet e-mail."
            : $"Votre facture {facture.NumeroLisible} de {RecuImprimable.Fcfa(facture.Montant.Valeur)} vous attend dans Shwo, "
                + "menu Paramètres, rubrique Abonnement et factures. "
                + (consignes is null ? "Pour savoir comment la régler, répondez simplement à cet e-mail." : $"Pour la régler : {consignes}");

        string texte = $"""
            Bonjour,

            L'abonnement {abonnement.Forfait} de {centre} à Shwo prend fin {quand}, le {fin}.

            {suite}

            {action}

            L'équipe Shwo
            """;

        string html = $"""
            <!DOCTYPE html>
            <html lang="fr">
            <body style="margin:0;padding:24px;background:#f7f5fd;font-family:Arial,Helvetica,sans-serif;color:#1c1236;">
              <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;">
                <tr><td style="padding:32px;">
                  <p style="margin:0 0 24px;font-size:20px;font-weight:bold;color:#6439d2;">Shwo</p>
                  <p style="margin:0 0 16px;">Bonjour,</p>
                  <p style="margin:0 0 16px;">L'abonnement <strong>{E(abonnement.Forfait)}</strong> de <strong>{E(centre)}</strong> à Shwo prend fin {quand}, le <strong>{fin}</strong>.</p>
                  <p style="margin:0 0 16px;">{suite}</p>
                  <p style="margin:0;">{E(action).ReplaceLineEndings("<br>")}</p>
                </td></tr>
              </table>
            </body>
            </html>
            """;

        return new MessageEmail(destinataire, $"Votre abonnement Shwo prend fin le {fin}", html, texte);
    }

    /// <summary>La mise en page commune : un message, un bouton, puis la durée du lien et quoi faire en cas d'erreur.</summary>
    /// <param name="introduction">Déjà en HTML : les noms saisis y sont échappés par l'appelant.</param>
    private static string Html(string introduction, string bouton, string lien, string validite, string sinon) => $"""
        <!DOCTYPE html>
        <html lang="fr">
        <body style="margin:0;padding:24px;background:#f7f5fd;font-family:Arial,Helvetica,sans-serif;color:#1c1236;">
          <table role="presentation" width="100%" cellpadding="0" cellspacing="0" style="max-width:560px;margin:0 auto;background:#ffffff;border-radius:12px;">
            <tr><td style="padding:32px;">
              <p style="margin:0 0 24px;font-size:20px;font-weight:bold;color:#6439d2;">Shwo</p>
              {introduction}
              <p style="margin:24px 0;">
                <a href="{E(lien)}" style="display:inline-block;padding:12px 24px;background:#6439d2;color:#ffffff;text-decoration:none;border-radius:8px;font-weight:bold;">{E(bouton)}</a>
              </p>
              <p style="margin:0 0 16px;font-size:14px;color:#5b5370;">{E(validite)}</p>
              <p style="margin:0;font-size:14px;color:#5b5370;">{E(sinon)}</p>
            </td></tr>
          </table>
        </body>
        </html>
        """;

    private static string E(string texte) => WebUtility.HtmlEncode(texte);
}
