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

    private readonly ServiceProvider _services = Construire(postgres.Connexion, postgres.CentreDeTest);

    private static ServiceProvider Construire(string connexion, Guid centreId)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Cle"] = Cle })
            .Build();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(connexion);
        services.AddIdentite(configuration);
        // Comme l'API pour une personne connectée : tout se passe dans le centre de test.
        services.AddScoped<ICentreCourant>(_ => new CentreFixe(centreId));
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
            .ExecuterAsync(new CreerUtilisateurCommande(email, "MotDePasse1!", Roles.Secretaire, site.Id)));
        Assert.True(creation.EstSucces, creation.Erreur?.Message);

        Resultat<ResultatConnexion> connexion = await DansUneRequeteAsync(sp => sp.GetRequiredService<SeConnecter>()
            .ExecuterAsync(new ConnexionCommande(email, "MotDePasse1!")));

        TokenValidationResult validation = await new JsonWebTokenHandler().ValidateTokenAsync(
            connexion.Valeur!.Jeton!.Valeur,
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
            .ExecuterAsync(new CreerUtilisateurCommande(email, "MotDePasse1!", Roles.Directeur, null)));

        Resultat<ResultatConnexion> connexion = await DansUneRequeteAsync(sp => sp.GetRequiredService<SeConnecter>()
            .ExecuterAsync(new ConnexionCommande(email, "MotDePasse2!")));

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
            .ExecuterAsync(new CreerUtilisateurCommande(email, "MotDePasse1!", Roles.Directeur, null)));

        for (int i = 0; i < 5; i++)
        {
            await DansUneRequeteAsync(sp => sp.GetRequiredService<SeConnecter>()
                .ExecuterAsync(new ConnexionCommande(email, "MauvaisMotDePasse1!")));
        }

        Resultat<ResultatConnexion> connexion = await DansUneRequeteAsync(sp => sp.GetRequiredService<SeConnecter>()
            .ExecuterAsync(new ConnexionCommande(email, "MotDePasse1!")));

        Assert.Equal("non-autorise", connexion.Erreur!.Code);
    }

    [Fact]
    public async Task Le_premier_directeur_n_est_plus_cree_une_fois_des_comptes_presents()
    {
        // D'autres tests de cette classe ont peut-être déjà créé des comptes : on vérifie la règle
        // en deux temps, d'abord la création si besoin, puis le refus une fois des comptes présents.
        string email = EmailUnique();
        await DansUneRequeteAsync(sp => sp.GetRequiredService<ServiceIdentite>()
            .CreerPremierDirecteurSiBesoinAsync(email, "MotDePasse1!", CancellationToken.None));

        bool creeUneSecondeFois = await DansUneRequeteAsync(sp => sp.GetRequiredService<ServiceIdentite>()
            .CreerPremierDirecteurSiBesoinAsync(EmailUnique(), "MotDePasse1!", CancellationToken.None));

        Assert.False(creeUneSecondeFois);
    }

    private async Task<(Guid Id, string Email)> CreerSecretaireAsync()
    {
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            await db.SaveChangesAsync();
        }

        string email = EmailUnique();
        Resultat<Guid> creation = await DansUneRequeteAsync(sp => sp.GetRequiredService<CreerUtilisateur>()
            .ExecuterAsync(new CreerUtilisateurCommande(email, "MotDePasse1!", Roles.Secretaire, site.Id)));
        return (creation.Valeur, email);
    }

    private Task<IdentiteVerifiee?> VerifierAsync(string email, string motDePasse) =>
        DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>().VerifierAsync(email, motDePasse, CancellationToken.None));

    private Task<bool> JetonValideAsync(Guid id, string tampon) =>
        DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>().JetonEncoreValideAsync(id, tampon, CancellationToken.None));

    [Fact]
    public async Task Un_compte_desactive_ne_se_connecte_plus_et_son_tampon_change()
    {
        (Guid id, string email) = await CreerSecretaireAsync();
        IdentiteVerifiee avant = (await VerifierAsync(email, "MotDePasse1!"))!;
        Assert.True(await JetonValideAsync(id, avant.Tampon));

        await DansUneRequeteAsync(async sp =>
        {
            await sp.GetRequiredService<IServiceIdentite>().DefinirActifAsync(id, false, CancellationToken.None);
            return true;
        });

        Assert.Null(await VerifierAsync(email, "MotDePasse1!"));
        Assert.False(await JetonValideAsync(id, avant.Tampon));
        CompteDto compte = (await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>().TrouverAsync(id, CancellationToken.None)))!;
        Assert.False(compte.Actif);
    }

    [Fact]
    public async Task Un_changement_de_role_remplace_l_ancien_role_et_retire_le_site()
    {
        (Guid id, string email) = await CreerSecretaireAsync();

        await DansUneRequeteAsync(async sp =>
        {
            await sp.GetRequiredService<IServiceIdentite>().ChangerRoleAsync(id, Roles.Directeur, null, CancellationToken.None);
            return true;
        });

        IdentiteVerifiee apres = (await VerifierAsync(email, "MotDePasse1!"))!;
        Assert.Equal(Roles.Directeur, apres.Utilisateur.Role);
        Assert.Null(apres.Utilisateur.SiteId);
        IReadOnlyList<CompteDto> comptes = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>().ListerAsync(CancellationToken.None));
        Assert.Equal(Roles.Directeur, comptes.Single(c => c.Id == id).Role);
    }

    [Fact]
    public async Task Une_reinitialisation_debloque_un_compte_bloque()
    {
        (Guid id, string email) = await CreerSecretaireAsync();
        for (int i = 0; i < 5; i++)
        {
            await VerifierAsync(email, "MauvaisMotDePasse1!");
        }

        Resultat<bool> resultat = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .ReinitialiserMotDePasseAsync(id, "Provisoire2026!", CancellationToken.None));

        Assert.True(resultat.EstSucces, resultat.Erreur?.Message);
        Assert.NotNull(await VerifierAsync(email, "Provisoire2026!"));
    }

    [Fact]
    public async Task Changer_son_mot_de_passe_renvoie_un_nouveau_tampon()
    {
        (Guid id, string email) = await CreerSecretaireAsync();
        IdentiteVerifiee avant = (await VerifierAsync(email, "MotDePasse1!"))!;

        Resultat<IdentiteVerifiee> mauvais = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .ChangerMotDePasseAsync(id, "PasLeBon12345", "NouveauSecret9!", CancellationToken.None));
        Resultat<IdentiteVerifiee> bon = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .ChangerMotDePasseAsync(id, "MotDePasse1!", "NouveauSecret9!", CancellationToken.None));

        Assert.Equal("Le mot de passe actuel est incorrect.", mauvais.Erreur!.Message);
        Assert.NotEqual(avant.Tampon, bon.Valeur!.Tampon);
        Assert.False(await JetonValideAsync(id, avant.Tampon));
        Assert.True(await JetonValideAsync(id, bon.Valeur.Tampon));
    }

    [Fact]
    public async Task Un_compte_apprenant_porte_son_apprenant_et_reste_unique()
    {
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        Shwo.Domain.Apprenants.Apprenant apprenant = Shwo.Domain.Apprenants.Apprenant.Creer(
            "Mbarga", "Aïcha", Shwo.Domain.ValueObjects.Telephone.Creer("677123456"), null,
            Shwo.Domain.Apprenants.LangueInterface.Francais, site.Id);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            db.Apprenants.Add(apprenant);
            await db.SaveChangesAsync();
        }

        string email = EmailUnique();
        Resultat<Guid> creation = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .CreerCompteApprenantAsync(email, "Apprenant2026!", apprenant.Id, site.Id, CancellationToken.None));
        Assert.True(creation.EstSucces, creation.Erreur?.Message);

        IdentiteVerifiee verifiee = (await VerifierAsync(email, "Apprenant2026!"))!;
        Assert.Equal(Roles.Apprenant, verifiee.Utilisateur.Role);
        Assert.Equal(apprenant.Id, verifiee.Utilisateur.ApprenantId);
        Assert.True(await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .CompteApprenantExisteAsync(apprenant.Id, CancellationToken.None)));

        // Même si le cas d'usage était contourné, la base refuse un second compte pour le même apprenant.
        await Assert.ThrowsAnyAsync<Exception>(() => DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .CreerCompteApprenantAsync(EmailUnique(), "Apprenant2026!", apprenant.Id, site.Id, CancellationToken.None)));
    }

    private Task<IdentiteVerifiee?> TrouverPourGoogleAsync(string sujet, string email) =>
        DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>().TrouverPourGoogleAsync(sujet, email, CancellationToken.None));

    private Task<bool> LierGoogleAsync(Guid id, string sujet) =>
        DansUneRequeteAsync(async sp =>
        {
            await sp.GetRequiredService<IServiceIdentite>().LierGoogleAsync(id, sujet, CancellationToken.None);
            return true;
        });

    [Fact]
    public async Task Google_retrouve_un_compte_par_son_email_puis_par_le_compte_google_lie()
    {
        (Guid id, string email) = await CreerSecretaireAsync();
        string sujet = Guid.NewGuid().ToString("N");

        // L'e-mail Google est comparé sans tenir compte de la casse, comme à la connexion par mot de passe.
        IdentiteVerifiee? parEmail = await TrouverPourGoogleAsync(sujet, email.ToUpperInvariant());
        Assert.Equal(id, parEmail?.Utilisateur.Id);

        await LierGoogleAsync(id, sujet);

        // Une fois lié, le compte est retrouvé même si l'adresse Google a changé.
        IdentiteVerifiee? parSujet = await TrouverPourGoogleAsync(sujet, "autre-adresse@gmail.com");
        Assert.Equal(id, parSujet?.Utilisateur.Id);
    }

    [Fact]
    public async Task Un_compte_lie_a_un_autre_compte_google_n_est_pas_retrouve_par_son_email()
    {
        (Guid id, string email) = await CreerSecretaireAsync();
        await LierGoogleAsync(id, Guid.NewGuid().ToString("N"));

        Assert.Null(await TrouverPourGoogleAsync(Guid.NewGuid().ToString("N"), email));
    }

    [Fact]
    public async Task Un_compte_desactive_n_est_pas_retrouve_par_google()
    {
        (Guid id, string email) = await CreerSecretaireAsync();
        await DansUneRequeteAsync(async sp =>
        {
            await sp.GetRequiredService<IServiceIdentite>().DefinirActifAsync(id, false, CancellationToken.None);
            return true;
        });

        Assert.Null(await TrouverPourGoogleAsync(Guid.NewGuid().ToString("N"), email));
    }

    [Fact]
    public async Task Un_compte_google_ne_peut_etre_lie_qu_a_un_seul_compte_shwo()
    {
        (Guid premier, _) = await CreerSecretaireAsync();
        (Guid second, _) = await CreerSecretaireAsync();
        string sujet = Guid.NewGuid().ToString("N");
        await LierGoogleAsync(premier, sujet);

        await Assert.ThrowsAnyAsync<Exception>(() => LierGoogleAsync(second, sujet));
    }
}
