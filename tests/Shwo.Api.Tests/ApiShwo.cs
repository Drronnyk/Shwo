using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Api.Tests;

/// <summary>
/// Démarre la vraie API en mémoire (Program.cs complet : authentification, contrôleurs, EF Core)
/// sur une base PostgreSQL neuve, créée pour la classe de tests puis supprimée.
/// Les requêtes HTTP ne passent pas par le réseau, mais par tout le reste du pipeline.
/// </summary>
public sealed class ApiShwo : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string EmailDirecteur = "directeur@tests.cm";
    public const string MotDePasseDirecteur = "Directeur2026";

    private readonly string _connexion = new NpgsqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("SHWO_TESTS_POSTGRES") ?? "Host=localhost;Port=5432;Username=shwo;Password=shwo_dev")
    {
        Database = $"shwo_tests_api_{Guid.NewGuid():N}",
    }.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // UseSetting : lu dès WebApplication.CreateBuilder, donc avant AddInfrastructure et AddIdentite.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Shwo", _connexion);
        builder.UseSetting("Jwt:Cle", "cle-des-tests-d-integration-assez-longue");
        builder.UseSetting("PremierDirecteur:Email", EmailDirecteur);
        builder.UseSetting("PremierDirecteur:MotDePasse", MotDePasseDirecteur);
        // La tâche de nuit écrirait en base pendant les scénarios : on la coupe pour des tests reproductibles.
        builder.UseSetting("TacheMensualites:Active", "false");
    }

    private ShwoDbContext NouveauContexte() =>
        new(new DbContextOptionsBuilder<ShwoDbContext>().UseNpgsql(_connexion).Options);

    public async Task InitializeAsync()
    {
        // Les tables doivent exister avant le démarrage : Program.cs crée alors le premier directeur.
        await using ShwoDbContext db = NouveauContexte();
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await using ShwoDbContext db = NouveauContexte();
        await db.Database.EnsureDeletedAsync();
    }

    /// <summary>Un client HTTP déjà connecté avec ce compte.</summary>
    public async Task<HttpClient> ClientConnecteAsync(string email, string motDePasse)
    {
        HttpClient client = CreateClient();
        HttpResponseMessage reponse = await client.PostAsJsonAsync("/api/auth/connexion", new { email, motDePasse });
        reponse.EnsureSuccessStatusCode();

        JetonRecu jeton = (await reponse.Content.ReadFromJsonAsync<JetonRecu>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jeton.Valeur);
        return client;
    }

    public Task<HttpClient> DirecteurAsync() => ClientConnecteAsync(EmailDirecteur, MotDePasseDirecteur);

    private sealed record JetonRecu(string Valeur, DateTimeOffset Expiration);
}
