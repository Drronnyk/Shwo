using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Shwo.Application.Abstractions;
using Npgsql;
using Shwo.Application.Securite;
using Shwo.Domain.Centres;
using Shwo.Infrastructure.Identite;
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
    public const string MotDePasseDirecteur = "Directeur2026!";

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
        // Les e-mails restent dans une boîte d'envoi en mémoire : les tests y lisent les liens d'invitation.
        builder.ConfigureTestServices(services => services.AddSingleton<IEnvoyeurEmail>(BoiteDEnvoi));
        // La tâche de nuit écrirait en base pendant les scénarios : on la coupe pour des tests reproductibles.
    }

    /// <summary>Les e-mails « envoyés » par l'API pendant les tests.</summary>
    public BoiteDEnvoi BoiteDEnvoi { get; } = new();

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

    /// <summary>
    /// Un autre centre de langues et son directeur, déjà connecté. En attendant l'espace d'administration (J21),
    /// on les crée directement en base, comme le fera l'administrateur de la plateforme.
    /// </summary>
    public async Task<HttpClient> DirecteurDUnAutreCentreAsync()
    {
        string email = $"directeur-{Guid.NewGuid():N}@autre-centre.cm";
        const string motDePasse = "Directeur2026!";

        await using (AsyncServiceScope portee = Services.CreateAsyncScope())
        {
            ShwoDbContext db = portee.ServiceProvider.GetRequiredService<ShwoDbContext>();
            Centre centre = Centre.Creer("Autre centre", DateTimeOffset.UtcNow);
            db.Centres.Add(centre);
            await db.SaveChangesAsync();

            UserManager<Utilisateur> utilisateurs = portee.ServiceProvider.GetRequiredService<UserManager<Utilisateur>>();
            Utilisateur directeur = new() { Id = Guid.CreateVersion7(), UserName = Guid.NewGuid().ToString(), Email = email, CentreId = centre.Id };
            IdentityResult creation = await utilisateurs.CreateAsync(directeur, motDePasse);
            Assert.True(creation.Succeeded, string.Join(" ", creation.Errors.Select(e => e.Description)));
            await utilisateurs.AddToRoleAsync(directeur, Roles.Directeur);
        }

        return await ClientConnecteAsync(email, motDePasse);
    }

    private sealed record JetonRecu(string Valeur, DateTimeOffset Expiration);
}

/// <summary>Garde les e-mails au lieu de les envoyer.</summary>
public sealed class BoiteDEnvoi : IEnvoyeurEmail
{
    private readonly List<MessageEmail> _messages = [];

    public IReadOnlyList<MessageEmail> Pour(string destinataire)
    {
        lock (_messages)
        {
            return _messages.Where(m => m.Destinataire == destinataire).ToList();
        }
    }

    public Task<bool> EnvoyerAsync(MessageEmail message, CancellationToken ct)
    {
        lock (_messages)
        {
            _messages.Add(message);
        }

        return Task.FromResult(true);
    }
}
