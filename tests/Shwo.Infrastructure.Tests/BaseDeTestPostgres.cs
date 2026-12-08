using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// Crée une base PostgreSQL neuve pour chaque classe de tests, y applique les migrations,
/// puis la supprime à la fin. Les tests vérifient ainsi la vraie base, avec le vrai SQL.
/// </summary>
/// <remarks>
/// En local : lancer d'abord « docker compose up -d ». En CI : le service postgres du workflow.
/// </remarks>
public sealed class BaseDeTestPostgres : IAsyncLifetime
{
    private const string ConnexionParDefaut = "Host=localhost;Port=5432;Username=shwo;Password=shwo_dev";

    private readonly string _connexion;

    public BaseDeTestPostgres()
    {
        string serveur = Environment.GetEnvironmentVariable("SHWO_TESTS_POSTGRES") ?? ConnexionParDefaut;
        _connexion = new NpgsqlConnectionStringBuilder(serveur)
        {
            Database = $"shwo_tests_{Guid.NewGuid():N}",
        }.ConnectionString;
    }

    /// <summary>La chaîne de connexion de la base de test, pour monter un conteneur d'injection complet.</summary>
    public string Connexion => _connexion;

    /// <summary>Un nouveau DbContext, comme au début d'une nouvelle requête HTTP.</summary>
    public ShwoDbContext NouveauContexte() =>
        new(new DbContextOptionsBuilder<ShwoDbContext>().UseNpgsql(_connexion).Options);

    public async Task InitializeAsync()
    {
        await using ShwoDbContext db = NouveauContexte();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using ShwoDbContext db = NouveauContexte();
        await db.Database.EnsureDeletedAsync();
    }
}
