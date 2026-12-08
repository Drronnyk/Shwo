using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Infrastructure.Persistance;

/// <summary>
/// La session de travail avec la base PostgreSQL. Elle implémente aussi l'unité de travail :
/// SaveChangesAsync enregistre toutes les modifications d'un cas d'usage dans une seule transaction.
/// </summary>
public sealed class ShwoDbContext(DbContextOptions<ShwoDbContext> options) : DbContext(options), IUniteDeTravail
{
    public DbSet<Site> Sites => Set<Site>();

    public DbSet<Langue> Langues => Set<Langue>();

    public DbSet<Tarif> Tarifs => Set<Tarif>();

    public DbSet<Apprenant> Apprenants => Set<Apprenant>();

    public DbSet<Inscription> Inscriptions => Set<Inscription>();

    public Task SauvegarderAsync(CancellationToken ct) => SaveChangesAsync(ct);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Applique toutes les classes IEntityTypeConfiguration de ce projet (dossier Configurations).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShwoDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Partout où le domaine utilise Montant ou Telephone, la base stocke une valeur simple.
        configurationBuilder.Properties<Domain.ValueObjects.Montant>()
            .HaveConversion<Conversions.MontantConverter>()
            .HavePrecision(12, 0);

        configurationBuilder.Properties<Domain.ValueObjects.Telephone>()
            .HaveConversion<Conversions.TelephoneConverter>()
            .HaveMaxLength(13);

        // Les enums sont stockés en texte ("OrangeMoney") : lisible en base, et sans danger si on réordonne l'enum.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
    }
}
