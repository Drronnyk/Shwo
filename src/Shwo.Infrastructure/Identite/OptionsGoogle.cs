namespace Shwo.Infrastructure.Identite;

/// <summary>
/// Section « Google » de la configuration : la connexion et la carte des sites. Les deux valeurs finissent dans le
/// navigateur, ce ne sont donc pas des secrets ; elles changent d'un environnement à l'autre, d'où les variables
/// Google__ClientId et Google__CleCartes en ligne. Chacune est facultative.
/// </summary>
public sealed class OptionsGoogle
{
    public const string Section = "Google";

    /// <summary>L'« ID client » créé dans Google Cloud (se termine par .apps.googleusercontent.com). Vide : pas de bouton Google.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>
    /// La clé « Maps JavaScript API ». Le navigateur l'envoie à Google, chacun peut donc la lire : ce qui la protège, ce
    /// sont ses restrictions (adresses de Shwo, cette seule API, limite par jour). Vide : la carte reste OpenStreetMap.
    /// </summary>
    public string CleCartes { get; set; } = string.Empty;
}
