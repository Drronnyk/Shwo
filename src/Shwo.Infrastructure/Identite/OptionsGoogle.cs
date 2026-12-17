namespace Shwo.Infrastructure.Identite;

/// <summary>
/// Section « Google » de la configuration. L'identifiant client n'est pas un secret (il est visible dans
/// la page de connexion), mais il change d'un environnement à l'autre : variable Google__ClientId en production.
/// Vide : la connexion avec Google est éteinte et le bouton n'apparaît pas.
/// </summary>
public sealed class OptionsGoogle
{
    public const string Section = "Google";

    /// <summary>L'« ID client » créé dans Google Cloud (se termine par .apps.googleusercontent.com).</summary>
    public string ClientId { get; set; } = string.Empty;
}
