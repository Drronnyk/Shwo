using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shwo.Application.Abstractions;
using Shwo.Domain.Centres;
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

    /// <summary>Le centre de langues auquel appartiennent les données des tests, sauf mention contraire.</summary>
    public Guid CentreDeTest => _centreDeTest.Id;

    private readonly Centre _centreDeTest = Centre.Creer("Centre de test", DateTimeOffset.UtcNow);

    /// <summary>Un nouveau DbContext dans le centre de test, comme au début d'une nouvelle requête HTTP.</summary>
    public ShwoDbContext NouveauContexte() => NouveauContexte(CentreDeTest);

    /// <summary>Un nouveau DbContext dans ce centre : il ne voit que ses données.</summary>
    public ShwoDbContext NouveauContexte(Guid centreId) => new(Options(), new CentreFixe(centreId));

    /// <summary>Un DbContext sans centre, comme pendant la connexion ou le démarrage de l'API.</summary>
    public ShwoDbContext NouveauContexteSansCentre() => new(Options());

    private DbContextOptions<ShwoDbContext> Options() =>
        new DbContextOptionsBuilder<ShwoDbContext>().UseNpgsql(_connexion).Options;

    public async Task InitializeAsync()
    {
        await using ShwoDbContext db = NouveauContexteSansCentre();
        await db.Database.MigrateAsync();

        // Le centre de test existe vraiment en base : les données qui portent son étiquette s'y rattachent.
        db.Centres.Add(_centreDeTest);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using ShwoDbContext db = NouveauContexteSansCentre();
        await db.Database.EnsureDeletedAsync();
    }
}

/// <summary>Un centre courant fixé à l'avance, à la place de celui lu dans le jeton par l'API.</summary>
public sealed class CentreFixe(Guid? centreId) : ICentreCourant
{
    public Guid? CentreId { get; } = centreId;
}
