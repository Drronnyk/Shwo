using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Npgsql;
using Shwo.Application;
using Shwo.Application.Abstractions;
using Shwo.Infrastructure.Identite;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// Ces tests créent chacun leur propre base (une base neuve, ou arrêtée à une ancienne migration) puis la suppriment.
/// Ils passent seuls, après les autres : créer et supprimer des bases pendant que d'autres tests travaillent
/// ralentit tout le serveur PostgreSQL.
/// </summary>
[CollectionDefinition(Nom, DisableParallelization = true)]
public sealed class CollectionBasesNeuves
{
    public const string Nom = "Bases neuves";
}

[Collection(CollectionBasesNeuves.Nom)]
public sealed class BasesNeuvesTests
{
    private const string Cle = "une-cle-de-test-assez-longue-pour-hmac-sha256";

    private static readonly Guid CentreHistorique = Guid.Parse("019b2500-0000-7000-8000-000000000001");

    private static string NouvelleBase() => new NpgsqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("SHWO_TESTS_POSTGRES") ?? "Host=localhost;Port=5432;Username=shwo;Password=shwo_dev")
    {
        Database = $"shwo_tests_{Guid.NewGuid():N}",
    }.ConnectionString;

    private static ShwoDbContext Contexte(string connexion) =>
        new(new DbContextOptionsBuilder<ShwoDbContext>().UseNpgsql(connexion).Options);

    /// <summary>
    /// Supprime la base de test. Les connexions gardées en réserve par Npgsql, ou l'autovacuum qui passe juste après
    /// des insertions, peuvent la retenir un instant : on réessaie quelques fois avant d'abandonner.
    /// </summary>
    private static async Task SupprimerAsync(string connexion)
    {
        for (int essai = 1; ; essai++)
        {
            NpgsqlConnection.ClearAllPools();
            try
            {
                await using ShwoDbContext db = Contexte(connexion);
                await db.Database.EnsureDeletedAsync();
                return;
            }
            catch (PostgresException erreur) when (erreur.SqlState == PostgresErrorCodes.InsufficientPrivilege && essai < 10)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(500 * essai));
            }
        }
    }

    [Fact]
    public async Task La_migration_echoue_en_listant_les_adresses_en_double()
    {
        // Une base au niveau de J17, avec deux apprenants de deux centres qui partagent une adresse.
        string connexion = NouvelleBase();
        try
        {
            await using ShwoDbContext db = Contexte(connexion);
            await db.GetService<IMigrator>().MigrateAsync("RattacherAuxCentres");
            Guid centreA = Guid.CreateVersion7(), centreB = Guid.CreateVersion7(), siteA = Guid.CreateVersion7(), siteB = Guid.CreateVersion7();
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO centres ("Id", "Nom", "CreeLe", "Actif") VALUES ({centreA}, 'A', now(), true), ({centreB}, 'B', now(), true);
                INSERT INTO sites ("Id", "Nom", "Ville", "CentreId") VALUES ({siteA}, 'Site A', 'Douala', {centreA}), ({siteB}, 'Site B', 'Douala', {centreB});
                """);
            foreach ((Guid site, Guid centre) in new[] { (siteA, centreA), (siteB, centreB) })
            {
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO apprenants ("Id", "Nom", "Prenom", "Telephone", "Email", "LangueInterface", "SiteId", "CentreId")
                    VALUES ({Guid.CreateVersion7()}, 'Mbarga', 'Aïcha', '+237677123456', 'doublon@shwo.cm', 'Francais', {site}, {centre});
                    """);
            }

            Exception echec = await Assert.ThrowsAnyAsync<Exception>(() => db.Database.MigrateAsync());

            Assert.Contains("doublon@shwo.cm", echec.ToString());
            Assert.Contains("apprenants", echec.ToString());
        }
        finally
        {
            await SupprimerAsync(connexion);
        }
    }

    [Fact]
    public async Task La_migration_fait_administrateur_le_plus_ancien_directeur_du_centre_historique_et_lui_seul()
    {
        // Une base au niveau de J17 : le centre historique, un autre centre, et trois directeurs créés à des moments
        // différents (les Id sont des UUID v7, rangés dans l'ordre de création).
        string connexion = NouvelleBase();
        DateTimeOffset debut = DateTimeOffset.UtcNow.AddDays(-30);
        Guid autreCentre = Guid.CreateVersion7(debut);
        Guid directeurAutreCentre = Guid.CreateVersion7(debut.AddMinutes(1));   // le plus ancien, mais dans un autre centre
        Guid premier = Guid.CreateVersion7(debut.AddMinutes(2));
        Guid second = Guid.CreateVersion7(debut.AddMinutes(3));
        Guid role = Guid.CreateVersion7(debut);
        try
        {
            await using ShwoDbContext db = Contexte(connexion);
            await db.GetService<IMigrator>().MigrateAsync("RattacherAuxCentres");
            await db.Database.ExecuteSqlAsync($"""
                INSERT INTO centres ("Id", "Nom", "CreeLe", "Actif") VALUES ({CentreHistorique}, 'BingDeutsch', now(), true), ({autreCentre}, 'Autre', now(), true)
                ON CONFLICT DO NOTHING;
                INSERT INTO roles ("Id", "Name", "NormalizedName") VALUES ({role}, 'Directeur', 'DIRECTEUR');
                """);
            foreach ((Guid id, Guid centre) in new[] { (second, CentreHistorique), (directeurAutreCentre, autreCentre), (premier, CentreHistorique) })
            {
                string email = $"{id:N}@shwo.cm";
                await db.Database.ExecuteSqlAsync($"""
                    INSERT INTO utilisateurs ("Id", "UserName", "NormalizedUserName", "Email", "NormalizedEmail", "EmailConfirmed",
                        "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "AccessFailedCount", "Actif", "CentreId")
                    VALUES ({id}, {email}, {email.ToUpperInvariant()}, {email}, {email.ToUpperInvariant()}, false, false, false, true, 0, true, {centre});
                    INSERT INTO utilisateurs_roles ("UserId", "RoleId") VALUES ({id}, {role});
                    """);
            }

            await db.Database.MigrateAsync();

            Dictionary<Guid, bool> drapeaux = await db.Users.AsNoTracking().ToDictionaryAsync(u => u.Id, u => u.EstAdministrateurPlateforme);
            Assert.True(drapeaux[premier]);
            Assert.False(drapeaux[second]);
            Assert.False(drapeaux[directeurAutreCentre]);

            // L'adresse ne sert plus d'identifiant : la même peut avoir un compte dans deux centres.
            Assert.All(await db.Users.AsNoTracking().ToListAsync(), u => Assert.Equal(u.Id.ToString(), u.UserName));
        }
        finally
        {
            await SupprimerAsync(connexion);
        }
    }

    [Fact]
    public async Task Le_premier_directeur_d_une_base_neuve_est_administrateur_de_la_plateforme()
    {
        string connexion = NouvelleBase();
        try
        {
            await using (ShwoDbContext db = Contexte(connexion))
            {
                await db.Database.MigrateAsync();
            }

            IConfiguration configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Cle"] = Cle })
                .Build();
            ServiceCollection collection = new();
            collection.AddLogging();
            collection.AddApplication();
            collection.AddInfrastructure(connexion);
            collection.AddIdentite(configuration);
            await using ServiceProvider services = collection.BuildServiceProvider();

            await using (AsyncServiceScope portee = services.CreateAsyncScope())
            {
                Assert.True(await portee.ServiceProvider.GetRequiredService<ServiceIdentite>()
                    .CreerPremierDirecteurSiBesoinAsync("ronny@shwo.cm", "Directeur2026!", CancellationToken.None, "BingDeutsch"));
            }

            await using (AsyncServiceScope portee = services.CreateAsyncScope())
            {
                IdentiteVerifiee? ronny = await portee.ServiceProvider.GetRequiredService<IServiceIdentite>()
                    .VerifierAsync("ronny@shwo.cm", "Directeur2026!", CancellationToken.None);
                Assert.True(ronny!.Utilisateur.EstAdministrateurPlateforme);
                Assert.Equal(Application.Securite.Roles.Directeur, ronny.Utilisateur.Role);

                // Le jeton le dit : c'est ce que la politique « Plateforme » exige.
                string jeton = portee.ServiceProvider.GetRequiredService<IGenerateurJeton>().Generer(ronny).Valeur;
                Assert.Equal("true", new JsonWebToken(jeton).GetClaim(GenerateurJeton.RevendicationAdministrateurPlateforme).Value);
            }
        }
        finally
        {
            await SupprimerAsync(connexion);
        }
    }
}
