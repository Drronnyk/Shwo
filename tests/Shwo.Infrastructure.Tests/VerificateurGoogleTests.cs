using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Shwo.Application.Abstractions;
using Shwo.Infrastructure.Identite;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// La vérification du jeton d'identité Google, avec une fausse clé de Google : on signe nous-mêmes
/// des jetons, bons ou mauvais, et on regarde lesquels passent.
/// </summary>
public sealed class VerificateurGoogleTests
{
    private const string ClientId = "shwo-test.apps.googleusercontent.com";

    private readonly RsaSecurityKey _cleDeGoogle = new(RSA.Create(2048)) { KeyId = "cle-google" };

    private VerificateurGoogle Verificateur(string clientId = ClientId)
    {
        OpenIdConnectConfiguration configuration = new() { Issuer = "https://accounts.google.com" };
        configuration.SigningKeys.Add(_cleDeGoogle);
        return new VerificateurGoogle(
            Options.Create(new OptionsGoogle { ClientId = clientId }),
            new StaticConfigurationManager<OpenIdConnectConfiguration>(configuration));
    }

    private static string Jeton(
        SecurityKey cle,
        string emetteur = "https://accounts.google.com",
        string audience = ClientId,
        bool emailVerifie = true,
        DateTime? expiration = null)
    {
        DateTime fin = expiration ?? DateTime.UtcNow.AddMinutes(30);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = emetteur,
            Audience = audience,
            IssuedAt = fin.AddHours(-1),
            NotBefore = fin.AddHours(-1),
            Expires = fin,
            Claims = new Dictionary<string, object>
            {
                ["sub"] = "1234567890",
                ["email"] = "awa@gmail.com",
                ["email_verified"] = emailVerifie,
            },
            SigningCredentials = new SigningCredentials(cle, SecurityAlgorithms.RsaSha256),
        });
    }

    [Fact]
    public async Task Un_jeton_signe_par_google_pour_shwo_donne_l_identite()
    {
        IdentiteGoogle? identite = await Verificateur().VerifierAsync(Jeton(_cleDeGoogle), CancellationToken.None);

        Assert.Equal(new IdentiteGoogle("1234567890", "awa@gmail.com", EmailVerifie: true), identite);
    }

    [Fact]
    public async Task L_emetteur_court_de_google_est_aussi_accepte()
    {
        IdentiteGoogle? identite = await Verificateur().VerifierAsync(
            Jeton(_cleDeGoogle, emetteur: "accounts.google.com"), CancellationToken.None);

        Assert.NotNull(identite);
    }

    [Fact]
    public async Task Une_adresse_non_verifiee_est_signalee()
    {
        IdentiteGoogle? identite = await Verificateur().VerifierAsync(Jeton(_cleDeGoogle, emailVerifie: false), CancellationToken.None);

        Assert.False(identite!.EmailVerifie);
    }

    [Fact]
    public async Task Un_jeton_signe_par_quelqu_un_d_autre_est_refuse()
    {
        RsaSecurityKey fausseCle = new(RSA.Create(2048)) { KeyId = "cle-google" };

        Assert.Null(await Verificateur().VerifierAsync(Jeton(fausseCle), CancellationToken.None));
    }

    [Fact]
    public async Task Un_jeton_destine_a_une_autre_application_est_refuse()
    {
        Assert.Null(await Verificateur().VerifierAsync(
            Jeton(_cleDeGoogle, audience: "autre-appli.apps.googleusercontent.com"), CancellationToken.None));
    }

    [Fact]
    public async Task Un_jeton_d_un_autre_emetteur_est_refuse()
    {
        Assert.Null(await Verificateur().VerifierAsync(Jeton(_cleDeGoogle, emetteur: "https://pirate.example"), CancellationToken.None));
    }

    [Fact]
    public async Task Un_jeton_expire_est_refuse()
    {
        Assert.Null(await Verificateur().VerifierAsync(
            Jeton(_cleDeGoogle, expiration: DateTime.UtcNow.AddHours(-1)), CancellationToken.None));
    }

    [Theory]
    [InlineData("pas-un-jeton")]
    [InlineData("")]
    public async Task Un_texte_qui_n_est_pas_un_jeton_est_refuse(string jeton)
    {
        Assert.Null(await Verificateur().VerifierAsync(jeton, CancellationToken.None));
    }

    [Fact]
    public async Task Sans_identifiant_client_configure_tout_est_refuse()
    {
        Assert.Null(await Verificateur(clientId: "").VerifierAsync(Jeton(_cleDeGoogle, audience: ""), CancellationToken.None));
    }
}
