using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Shwo.Infrastructure.Persistance;

/// <summary>
/// Utilisée uniquement par l'outil « dotnet ef » pour créer les migrations, sans démarrer l'API.
/// La chaîne de connexion n'est pas utilisée pour générer une migration, seulement pour l'appliquer.
/// </summary>
internal sealed class ShwoDbContextFactory : IDesignTimeDbContextFactory<ShwoDbContext>
{
    public ShwoDbContext CreateDbContext(string[] args)
    {
        string connexion = Environment.GetEnvironmentVariable("ConnectionStrings__Shwo")
            ?? "Host=localhost;Port=5432;Database=shwo;Username=shwo;Password=shwo_dev";

        DbContextOptions<ShwoDbContext> options = new DbContextOptionsBuilder<ShwoDbContext>()
            .UseNpgsql(ChaineConnexion.Normaliser(connexion))
            .Options;

        return new ShwoDbContext(options);
    }
}
