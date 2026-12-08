using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shwo.Application;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Domain.Referentiel;
using Shwo.Infrastructure.Identite;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// Les comptes et les jetons, avec le vrai ASP.NET Core Identity sur un vrai PostgreSQL.
/// </summary>
public sealed class IdentiteTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>, IDisposable
{
    private const string Cle = "une-cle-de-test-assez-longue-pour-hmac-sha256";

    private readonly ServiceProvider _services = Construire(postgres.Connexion);

    private static ServiceProvider Construire(string connexion)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Cle"] = Cle })
            .Build();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(connexion);
        services.AddIdentite(configuration);
        return services.BuildServiceProvider();
    }

    public void Dispose() => _services.Dispose();

    private async Task<T> DansUneRequeteAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using AsyncServiceScope portee = _services.CreateAsyncScope();
        return await action(portee.ServiceProvider);
    }

    private static string EmailUnique() => $"{Guid.NewGuid():N}@shwo.cm";

    [Fact]
    public async Task Un_compte_cree_peut_se_connecter_et_son_jeton_porte_role_et_site()
    {
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            await db.SaveChangesAsync();
        }

        string email = EmailUnique();
        Resultat<Guid> creation = await DansUneRequeteAsync(sp => sp.GetRequiredService<CreerUtilisateur>()
            .ExecuterAsync(new CreerUtilisateurCommande(email, "MotDePasse1", Roles.Secretaire, site.Id)));
        Assert.True(creation.EstSucces, creation.Erreur?.Message);

        Resultat<Jeton> connexion = await DansUneRequeteAsync(sp => sp.GetRequiredService<SeConnecter>()
            .ExecuterAsync(new ConnexionCommande(email, "MotDePasse1")));

        TokenValidationResult validation = await new JsonWebTokenHandler().ValidateTokenAsync(
            connexion.Valeur!.Valeur,
            new TokenValidationParameters
            {
                ValidIssuer = "shwo-api",
                ValidAudience = "shwo",
                IssuerSigningKey = GenerateurJeton.CleDeSignature(new OptionsJwt { Cle = Cle }),
            });
        Assert.True(validation.IsValid);
        Assert.Equal(Roles.Secretaire, validation.Claims["role"]);
        Assert.Equal(site.Id.ToString(), validation.Claims[GenerateurJeton.RevendicationSite]);
        Assert.Equal(creation.Valeur.ToString(), validation.Claims["sub"]);
    }

    [Fact]
    public async Task Un_mauvais_mot_de_passe_est_refuse()
    {
        string email = EmailUnique();
        await DansUneRequeteAsync(sp => sp.GetRequiredService<CreerUtilisateur>()
            .ExecuterAsync(new CreerUtilisateurCommande(email, "MotDePasse1", Roles.Directeur, null)));

        Resultat<Jeton> connexion = await DansUneRequeteAsync(sp => sp.GetRequiredService<SeConnecter>()
            .ExecuterAsync(new ConnexionCommande(email, "MotDePasse2")));

        Assert.Equal("non-autorise", connexion.Erreur!.Code);
    }

    [Fact]
    public async Task Un_mot_de_passe_trop_court_est_refuse_avec_un_message()
    {
        Resultat<Guid> creation = await DansUneRequeteAsync(sp => sp.GetRequiredService<CreerUtilisateur>()
            .ExecuterAsync(new CreerUtilisateurCommande(EmailUnique(), "court", Roles.Directeur, null)));

        Assert.Equal("saisie-invalide", creation.Erreur!.Code);
        Assert.Contains("au moins 10 caractères", creation.Erreur.Message);
    }

    [Fact]
    public async Task Apres_cinq_echecs_le_compte_est_bloque_meme_avec_le_bon_mot_de_passe()
    {
        string email = EmailUnique();
        await DansUneRequeteAsync(sp => sp.GetRequiredService<CreerUtilisateur>()
            .ExecuterAsync(new CreerUtilisateurCommande(email, "MotDePasse1", Roles.Directeur, null)));

        for (int i = 0; i < 5; i++)
        {
            await DansUneRequeteAsync(sp => sp.GetRequiredService<SeConnecter>()
                .ExecuterAsync(new ConnexionCommande(email, "MauvaisMotDePasse1")));
        }

        Resultat<Jeton> connexion = await DansUneRequeteAsync(sp => sp.GetRequiredService<SeConnecter>()
            .ExecuterAsync(new ConnexionCommande(email, "MotDePasse1")));

        Assert.Equal("non-autorise", connexion.Erreur!.Code);
    }

    [Fact]
    public async Task Le_premier_directeur_n_est_plus_cree_une_fois_des_comptes_presents()
    {
        // D'autres tests de cette classe ont peut-être déjà créé des comptes : on vérifie la règle
        // en deux temps, d'abord la création si besoin, puis le refus une fois des comptes présents.
        string email = EmailUnique();
        await DansUneRequeteAsync(sp => sp.GetRequiredService<ServiceIdentite>()
            .CreerPremierDirecteurSiBesoinAsync(email, "MotDePasse1", CancellationToken.None));

        bool creeUneSecondeFois = await DansUneRequeteAsync(sp => sp.GetRequiredService<ServiceIdentite>()
            .CreerPremierDirecteurSiBesoinAsync(EmailUnique(), "MotDePasse1", CancellationToken.None));

        Assert.False(creeUneSecondeFois);
    }
}
