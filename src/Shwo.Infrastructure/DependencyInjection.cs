using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Shwo.Application.Abstractions;
using Shwo.Application.Recus;
using Shwo.Infrastructure.Identite;
using Shwo.Infrastructure.Persistance;
using Shwo.Infrastructure.Persistance.Depots;
using Shwo.Infrastructure.Recus;

namespace Shwo.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Branche PostgreSQL et les dépôts. Appelée une seule fois, dans Program.cs (la composition root).
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connexionPostgres)
    {
        if (string.IsNullOrWhiteSpace(connexionPostgres))
        {
            throw new InvalidOperationException(
                "La chaîne de connexion « ConnectionStrings:Shwo » est absente de la configuration.");
        }

        // SplitQuery : une inscription se charge avec ses échéances ET ses paiements. En une seule requête SQL,
        // chaque échéance serait répétée pour chaque paiement (produit cartésien). Deux requêtes, c'est plus léger.
        services.AddDbContext<ShwoDbContext>(options => options.UseNpgsql(
            ChaineConnexion.Normaliser(connexionPostgres),
            npgsql => npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        // Un seul DbContext par requête HTTP : l'unité de travail et les dépôts partagent la même instance.
        services.AddScoped<IUniteDeTravail>(sp => sp.GetRequiredService<ShwoDbContext>());
        services.AddScoped<ICentreDepot, CentreDepot>();
        services.AddScoped<ICompteurUsage, CompteurUsage>();
        services.AddScoped<ISiteDepot, SiteDepot>();
        services.AddScoped<ILangueDepot, LangueDepot>();
        services.AddScoped<ITarifDepot, TarifDepot>();
        services.AddScoped<IApprenantDepot, ApprenantDepot>();
        services.AddScoped<IInscriptionDepot, InscriptionDepot>();
        services.AddScoped<IMembrePersonnelDepot, MembrePersonnelDepot>();
        services.AddScoped<IDocumentDepot, DocumentDepot>();
        services.AddScoped<ISessionDepot, SessionDepot>();
        services.AddScoped<ICreneauDepot, CreneauDepot>();
        services.AddScoped<IJourFermeDepot, JourFermeDepot>();
        services.AddScoped<IJournalDepot, JournalDepot>();
        services.AddScoped<IExamenDepot, ExamenDepot>();
        services.AddScoped<IPhotoDepot, PhotoDepot>();
        services.AddScoped<IForfaitDepot, ForfaitDepot>();
        services.AddScoped<IFactureDepot, FactureDepot>();

        // Sans état : une seule instance suffit.
        services.AddSingleton<IGenerateurRecu, GenerateurRecu>();
        services.AddSingleton<Application.Plateforme.IGenerateurFacture, GenerateurFacture>();

        // Les seules lectures par-dessus le filtre de centre : l'administration de la plateforme et l'unicité des e-mails.
        services.AddScoped<IPlateformeDepot, PlateformeDepot>();
        services.AddScoped<IUniciteEmail, UniciteEmail>();

        return services;
    }

    /// <summary>
    /// Branche les comptes utilisateurs (ASP.NET Core Identity) et la fabrication des jetons JWT.
    /// Refuse de démarrer si la clé de signature est absente ou trop courte.
    /// </summary>
    public static IServiceCollection AddIdentite(this IServiceCollection services, IConfiguration configuration)
    {
        OptionsJwt jwt = configuration.GetSection(OptionsJwt.Section).Get<OptionsJwt>() ?? new OptionsJwt();
        if (jwt.Cle.Length < OptionsJwt.LongueurMinimaleCle)
        {
            throw new InvalidOperationException(
                $"La clé « Jwt:Cle » est absente ou fait moins de {OptionsJwt.LongueurMinimaleCle} caractères. "
                + "En développement : dotnet user-secrets set \"Jwt:Cle\" \"<une longue phrase secrète>\" --project src/Shwo.Api");
        }

        services.Configure<OptionsJwt>(configuration.GetSection(OptionsJwt.Section));

        services
            .AddIdentityCore<Utilisateur>(options =>
            {
                // Identity ne sait vérifier l'unicité que sur toute la base : ValidateurEmailParCentre s'en charge.
                options.User.RequireUniqueEmail = false;
                // Au moins 10 caractères, avec majuscule, minuscule, chiffre et caractère spécial (les quatre exigés
                // par défaut par Identity). Les mots de passe déjà créés restent valables : la règle joue à la saisie.
                options.Password.RequiredLength = 10;
                options.Password.RequireNonAlphanumeric = true;
                // Après 5 mauvais mots de passe, le compte est bloqué 15 minutes : on freine qui essaie de deviner.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddUserValidator<ValidateurEmailParCentre>()
            .AddErrorDescriber<ErreursIdentiteEnFrancais>()
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ShwoDbContext>();

        services.AddScoped<ServiceIdentite>();
        services.AddScoped<IServiceIdentite>(sp => sp.GetRequiredService<ServiceIdentite>());
        services.AddSingleton<IGenerateurJeton, GenerateurJeton>();

        // Connexion avec Google : les clés publiques de Google ne sont téléchargées qu'à la première connexion.
        services.Configure<OptionsGoogle>(configuration.GetSection(OptionsGoogle.Section));
        services.AddSingleton<IConfigurationManager<OpenIdConnectConfiguration>>(_ =>
            new ConfigurationManager<OpenIdConnectConfiguration>(
                VerificateurGoogle.Decouverte, new OpenIdConnectConfigurationRetriever(), new HttpDocumentRetriever()));
        services.AddSingleton<IVerificateurGoogle, VerificateurGoogle>();

        return services;
    }

    /// <summary>
    /// Applique les migrations manquantes si « Base:MigrerAuDemarrage » vaut true (la version en ligne).
    /// En développement, on garde « dotnet ef database update » : voir la migration passer fait partie du travail.
    /// </summary>
    public static async Task MigrerBaseSiDemandeAsync(this IServiceProvider services, IConfiguration configuration)
    {
        if (!configuration.GetValue<bool>("Base:MigrerAuDemarrage"))
        {
            return;
        }

        await using AsyncServiceScope portee = services.CreateAsyncScope();
        await portee.ServiceProvider.GetRequiredService<ShwoDbContext>().Database.MigrateAsync();
    }

    /// <summary>
    /// Crée le premier centre et son directeur (section « PremierDirecteur » : Email, MotDePasse et Centre, le nom
    /// du centre) si la base n'a encore aucun compte.
    /// </summary>
    public static async Task InitialiserComptesAsync(this IServiceProvider services, IConfiguration configuration)
    {
        await using AsyncServiceScope portee = services.CreateAsyncScope();
        ServiceIdentite identite = portee.ServiceProvider.GetRequiredService<ServiceIdentite>();
        await identite.CreerPremierDirecteurSiBesoinAsync(
            configuration["PremierDirecteur:Email"],
            configuration["PremierDirecteur:MotDePasse"],
            CancellationToken.None,
            configuration["PremierDirecteur:Centre"]);
    }
}
