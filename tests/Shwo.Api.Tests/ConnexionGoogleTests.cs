using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shwo.Application.Abstractions;

namespace Shwo.Api.Tests;

/// <summary>
/// La connexion avec Google de bout en bout. Google est simulé : seuls les jetons que le test déclare sont
/// reconnus. La vraie vérification de signature est testée à part (VerificateurGoogleTests).
/// </summary>
public sealed class ConnexionGoogleTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private const string ClientId = "shwo-tests.apps.googleusercontent.com";

    private sealed class FauxGoogle : IVerificateurGoogle
    {
        public Dictionary<string, IdentiteGoogle> Jetons { get; } = [];

        public Task<IdentiteGoogle?> VerifierAsync(string jetonGoogle, CancellationToken ct) =>
            Task.FromResult(Jetons.GetValueOrDefault(jetonGoogle));
    }

    private readonly FauxGoogle _google = new();

    private WebApplicationFactory<Program> AvecGoogle(string? clientId = ClientId) =>
        api.WithWebHostBuilder(b =>
        {
            b.UseSetting("Google:ClientId", clientId ?? string.Empty);
            b.ConfigureTestServices(s => s.AddSingleton<IVerificateurGoogle>(_google));
        });

    /// <summary>Un compte du personnel créé par le directeur, et un jeton Google simulé à son adresse.</summary>
    private async Task<string> CompteEtJetonGoogleAsync(string role)
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid? siteId = null;
        if (role != "Directeur")
        {
            siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Site Google {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        }

        string email = $"google-{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "MotDePasse2026!", role, siteId }, HttpStatusCode.Created);

        string jeton = $"jeton-google-{n}";
        _google.Jetons[jeton] = new IdentiteGoogle($"sujet-{n}", email, EmailVerifie: true);
        return jeton;
    }

    [Fact]
    public async Task Le_front_connait_l_identifiant_client_google()
    {
        JsonElement configuration = await AvecGoogle().CreateClient().LireAsync("/api/auth/google/configuration");

        Assert.Equal(ClientId, configuration.GetProperty("clientId").GetString());
    }

    [Fact]
    public async Task Sans_identifiant_client_le_bouton_google_reste_cache()
    {
        JsonElement configuration = await AvecGoogle(clientId: null).CreateClient().LireAsync("/api/auth/google/configuration");

        Assert.Equal(JsonValueKind.Null, configuration.GetProperty("clientId").ValueKind);
    }

    [Theory]
    [InlineData("Secretaire")]
    [InlineData("Directeur")]
    public async Task Une_secretaire_ou_un_directeur_se_connecte_avec_google(string role)
    {
        string jetonGoogle = await CompteEtJetonGoogleAsync(role);
        HttpClient client = AvecGoogle().CreateClient();

        JsonElement jeton = await client.PosterAsync("/api/auth/google", new { jetonGoogle }, HttpStatusCode.OK);

        // Le jeton Shwo obtenu ouvre l'API comme après une connexion par mot de passe.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton.GetProperty("valeur").GetString());
        JsonElement moi = await client.LireAsync("/api/auth/moi");
        Assert.Equal(role, moi.GetProperty("role").GetString());
    }

    [Fact]
    public async Task Un_enseignant_garde_le_mot_de_passe()
    {
        string jetonGoogle = await CompteEtJetonGoogleAsync("Enseignant");

        await AvecGoogle().CreateClient().PosterAsync("/api/auth/google", new { jetonGoogle }, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task L_administrateur_de_la_plateforme_garde_le_mot_de_passe()
    {
        // Le premier directeur des tests administre aussi la plateforme.
        _google.Jetons["jeton-admin"] = new IdentiteGoogle("sujet-admin", ApiShwo.EmailDirecteur, EmailVerifie: true);

        await AvecGoogle().CreateClient().PosterAsync("/api/auth/google", new { jetonGoogle = "jeton-admin" }, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Une_adresse_inconnue_ne_cree_pas_de_compte()
    {
        _google.Jetons["jeton-inconnu"] = new IdentiteGoogle("sujet-inconnu", "inconnu@gmail.com", EmailVerifie: true);

        await AvecGoogle().CreateClient().PosterAsync("/api/auth/google", new { jetonGoogle = "jeton-inconnu" }, HttpStatusCode.Unauthorized);
    }
}
