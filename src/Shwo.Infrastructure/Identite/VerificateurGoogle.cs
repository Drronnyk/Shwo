using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Shwo.Application.Abstractions;

namespace Shwo.Infrastructure.Identite;

/// <summary>
/// Vérifie le jeton d'identité Google comme le recommande Google : signé par l'une de ses clés publiques,
/// émis par accounts.google.com, destiné à notre identifiant client, et pas expiré.
/// </summary>
/// <remarks>
/// Les clés publiques de Google changent régulièrement : le gestionnaire de configuration les télécharge
/// depuis la découverte OpenID de Google et les garde en cache. Aucun secret n'est nécessaire.
/// </remarks>
internal sealed class VerificateurGoogle(
    IOptions<OptionsGoogle> options,
    IConfigurationManager<OpenIdConnectConfiguration> configurationGoogle) : IVerificateurGoogle
{
    public const string Decouverte = "https://accounts.google.com/.well-known/openid-configuration";

    private static readonly string[] Emetteurs = ["https://accounts.google.com", "accounts.google.com"];

    public async Task<IdentiteGoogle?> VerifierAsync(string jetonGoogle, CancellationToken ct)
    {
        string clientId = options.Value.ClientId;
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(jetonGoogle))
        {
            return null;
        }

        OpenIdConnectConfiguration configuration = await configurationGoogle.GetConfigurationAsync(ct);
        TokenValidationResult validation = await new JsonWebTokenHandler().ValidateTokenAsync(
            jetonGoogle,
            new TokenValidationParameters
            {
                ValidIssuers = Emetteurs,
                ValidAudience = clientId,
                IssuerSigningKeys = configuration.SigningKeys,
                ValidateLifetime = true,
            });

        if (!validation.IsValid
            || validation.SecurityToken is not JsonWebToken jeton
            || !jeton.TryGetPayloadValue("sub", out string? sujet)
            || !jeton.TryGetPayloadValue("email", out string? email)
            || string.IsNullOrEmpty(sujet)
            || string.IsNullOrEmpty(email))
        {
            return null;
        }

        // Google l'envoie comme un booléen ; on accepte aussi le texte « true », par prudence.
        bool verifie = (jeton.TryGetPayloadValue("email_verified", out bool booleen) && booleen)
            || (jeton.TryGetPayloadValue("email_verified", out string? texte) && texte == "true");
        return new IdentiteGoogle(sujet, email, verifie);
    }
}
