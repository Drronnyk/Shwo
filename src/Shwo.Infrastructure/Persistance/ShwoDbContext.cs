using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Infrastructure.Identite;

namespace Shwo.Infrastructure.Persistance;

/// <summary>
/// La session de travail avec la base PostgreSQL. Elle implémente aussi l'unité de travail :
/// SaveChangesAsync enregistre toutes les modifications d'un cas d'usage dans une seule transaction.
/// Elle hérite d'IdentityDbContext : les comptes utilisateurs vivent dans la même base.
/// </summary>
public sealed class ShwoDbContext(DbContextOptions<ShwoDbContext> options) : IdentityDbContext<Utilisateur, IdentityRole<Guid>, Guid>(options), IUniteDeTravail
{
    /// <summary>Les centres de langues clients de Shwo (les tenants).</summary>
    public DbSet<Centre> Centres => Set<Centre>();

    public DbSet<Site> Sites => Set<Site>();

    public DbSet<Langue> Langues => Set<Langue>();

    public DbSet<Tarif> Tarifs => Set<Tarif>();


    public DbSet<Apprenant> Apprenants => Set<Apprenant>();

    public DbSet<Inscription> Inscriptions => Set<Inscription>();

    public DbSet<MembrePersonnel> MembresPersonnel => Set<MembrePersonnel>();

    public Task SauvegarderAsync(CancellationToken ct) => SaveChangesAsync(ct);

    /// <summary>La séquence PostgreSQL qui numérote les reçus de paiement.</summary>
    internal const string SequenceNumerosRecus = "numeros_recus";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Crée d'abord les tables d'Identity (comptes, rôles…), puis on les renomme à notre façon.
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Utilisateur>().ToTable("utilisateurs");
        modelBuilder.Entity<IdentityRole<Guid>>().ToTable("roles");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("utilisateurs_roles");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("utilisateurs_revendications");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("utilisateurs_connexions_externes");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("utilisateurs_jetons");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("roles_revendications");
        modelBuilder.Entity<Utilisateur>().HasOne<Site>().WithMany().HasForeignKey(u => u.SiteId).OnDelete(DeleteBehavior.Restrict);
        // Un apprenant a au plus un compte : l'index unique le garantit même si deux secrétaires cliquent en même temps.
        modelBuilder.Entity<Utilisateur>().HasOne<Apprenant>().WithMany().HasForeignKey(u => u.ApprenantId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Utilisateur>().HasIndex(u => u.ApprenantId).IsUnique();

        modelBuilder.HasSequence<long>(SequenceNumerosRecus).StartsAt(1).IncrementsBy(1);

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
            .HaveMaxLength(16); // « + » et jusqu'à 15 chiffres (E.164), pour les numéros étrangers.

        // Les enums sont stockés en texte ("OrangeMoney") : lisible en base, et sans danger si on réordonne l'enum.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
    }
}
