namespace Shwo.Application.Abstractions;

/// <summary>Un e-mail prêt à partir : un destinataire, un objet, et le même contenu en HTML et en texte brut.</summary>
/// <param name="Texte">La version sans mise en forme : lue par les messageries qui n'affichent pas le HTML, et bien vue des filtres anti-spam.</param>
/// <param name="ReponseA">L'adresse qui reçoit les réponses (celle du centre). Null : l'adresse d'expédition.</param>
/// <param name="NomExpediteur">Le nom affiché à la place de « Shwo », quand le message vient d'un centre.</param>
public sealed record MessageEmail(
    string Destinataire, string Objet, string Html, string Texte, string? ReponseA = null, string? NomExpediteur = null);

/// <summary>
/// Envoie les e-mails transactionnels (bienvenue, mot de passe oublié…). L'Application ne sait pas par qui :
/// l'implémentation, Brevo ou le journal en développement, est dans l'Infrastructure.
/// </summary>
public interface IEnvoyeurEmail
{
    /// <summary>
    /// Vrai si le fournisseur a accepté le message. Un échec ne lève pas d'exception : un e-mail qui ne part pas
    /// ne doit pas annuler l'action qui l'a déclenché (le compte reste créé), c'est à l'appelant de décider quoi en dire.
    /// </summary>
    Task<bool> EnvoyerAsync(MessageEmail message, CancellationToken ct);
}

/// <summary>Les adresses des pages du front vers lesquelles pointent les e-mails.</summary>
public interface ILiensFront
{
    /// <summary>La page « Créer mon mot de passe », avec le jeton de l'invitation.</summary>
    string CreerMotDePasse(string jeton);

    /// <summary>La page « Choisir un nouveau mot de passe », avec le jeton du lien « mot de passe oublié ».</summary>
    string ReinitialiserMotDePasse(string jeton);
}
