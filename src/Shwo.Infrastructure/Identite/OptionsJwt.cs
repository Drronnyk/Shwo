namespace Shwo.Infrastructure.Identite;

/// <summary>
/// Section « Jwt » de la configuration. La clé n'est jamais dans Git : en développement elle vient
/// des user-secrets, en production d'une variable d'environnement (Jwt__Cle).
/// </summary>
public sealed class OptionsJwt
{
    public const string Section = "Jwt";

    /// <summary>Taille minimale de la clé : HMAC-SHA256 demande au moins 256 bits (32 octets).</summary>
    public const int LongueurMinimaleCle = 32;

    public string Emetteur { get; set; } = "shwo-api";

    public string Audience { get; set; } = "shwo";

    public string Cle { get; set; } = string.Empty;

    /// <summary>Une journée de travail : la secrétaire se reconnecte chaque matin.</summary>
    public int DureeEnMinutes { get; set; } = 600;
}
