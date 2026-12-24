using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Api.Tests;

/// <summary>Ce dont l'hébergeur a besoin : une route de santé, et une base mise à jour au démarrage.</summary>
public sealed class MiseEnLigneTests
{
    private const string Email = "directeur@tests.cm";
    private const string MotDePasse = "Un-Mot-De-Passe-De-Test-1";

    [Fact]
    public async Task Sur_une_base_vide_l_API_cree_les_tables_puis_le_directeur_et_repond_sans_jeton_a_la_route_de_sante()
    {
        // La base n'existe même pas encore : c'est l'API qui prépare tout.
        string connexion = new NpgsqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable("SHWO_TESTS_POSTGRES") ?? "Host=localhost;Port=5432;Username=shwo;Password=shwo_dev")
        {
            Database = $"shwo_tests_ligne_{Guid.NewGuid():N}",
        }.ConnectionString;

        try
        {
            await using WebApplicationFactory<Program> api = new WebApplicationFactory<Program>().WithWebHostBuilder(hote =>
            {
                hote.UseEnvironment("Testing");
                hote.UseSetting("ConnectionStrings:Shwo", connexion);
                hote.UseSetting("Base:MigrerAuDemarrage", "true");
                hote.UseSetting("Jwt:Cle", "cle-des-tests-d-integration-assez-longue");
                hote.UseSetting("PremierDirecteur:Email", Email);
                hote.UseSetting("PremierDirecteur:MotDePasse", MotDePasse);
            });
            HttpClient client = api.CreateClient();

            HttpResponseMessage sante = await client.GetAsync("/api/sante");
            HttpResponseMessage connecte = await client.PostAsJsonAsync("/api/auth/connexion", new { email = Email, motDePasse = MotDePasse });

            Assert.Equal(HttpStatusCode.OK, sante.StatusCode);
            Assert.Equal(HttpStatusCode.OK, connecte.StatusCode);
        }
        finally
        {
            await using ShwoDbContext db = new(new DbContextOptionsBuilder<ShwoDbContext>().UseNpgsql(connexion).Options);
            await db.Database.EnsureDeletedAsync();
        }
    }
}
