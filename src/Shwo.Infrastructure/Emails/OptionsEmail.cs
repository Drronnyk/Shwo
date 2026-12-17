namespace Shwo.Infrastructure.Emails;

/// <summary>
/// Section « Email » de la configuration. La clé API est un secret : en développement dans les user-secrets
/// (dotnet user-secrets set "Email:CleApiBrevo" "xkeysib-…" --project src/Shwo.Api), en production dans la
/// variable Email__CleApiBrevo. Jamais dans appsettings.json ni dans le dépôt.
/// Sans clé, les e-mails ne partent pas : ils sont écrits dans le journal de l'API.
/// </summary>
public sealed class OptionsEmail
{
    public const string Section = "Email";

    /// <summary>La clé créée dans Brevo, menu « SMTP & API » > « Clés API » (commence par xkeysib-).</summary>
    public string CleApiBrevo { get; set; } = string.Empty;

    /// <summary>L'adresse d'expédition, vérifiée dans Brevo (idéalement sur un domaine authentifié).</summary>
    public string ExpediteurEmail { get; set; } = string.Empty;

    /// <summary>Le nom affiché dans la boîte de réception, à côté de l'adresse.</summary>
    public string ExpediteurNom { get; set; } = "Shwo";
}
