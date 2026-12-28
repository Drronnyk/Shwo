using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shwo.Application;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Infrastructure.Identite;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

/// <summary>Le lien « mot de passe oublié » avec le vrai ASP.NET Core Identity et la vraie base.</summary>
public sealed class ReinitialisationIdentiteTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>, IDisposable
{
    private const string Ancien = "Ancien2026!!";
    private const string Nouveau = "Nouveau2027!";
    private static readonly DateTimeOffset Maintenant = DateTimeOffset.UtcNow;

    private readonly ServiceProvider _services = Construire(postgres.Connexion, postgres.CentreDeTest);

    private static ServiceProvider Construire(string connexion, Guid centreId)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:Cle"] = "une-cle-de-test-assez-longue-pour-hmac-sha256" })
            .Build();

        ServiceCollection services = new();
        services.AddLogging();
        services.AddApplication();
        services.AddInfrastructure(connexion);
        services.AddIdentite(configuration);
        services.AddScoped<ICentreCourant>(_ => new CentreFixe(centreId));
        return services.BuildServiceProvider();
    }

    public void Dispose() => _services.Dispose();

    private async Task<T> DansUneRequeteAsync<T>(Func<IServiceIdentite, Task<T>> action)
    {
        await using AsyncServiceScope portee = _services.CreateAsyncScope();
        return await action(portee.ServiceProvider.GetRequiredService<IServiceIdentite>());
    }

    private async Task<(Guid Id, string Email)> CompteAsync()
    {
        string email = $"{Guid.NewGuid():N}@shwo.cm";
        Resultat<Guid> creation = await DansUneRequeteAsync(i => i.CreerAsync(email, Ancien, Roles.Directeur, null, default));
        Assert.True(creation.EstSucces, creation.Erreur?.Message);
        return (creation.Valeur, email);
    }

    private async Task<DemandeReinitialisation?> PreparerAsync(string email, DateTimeOffset? expireLe = null) =>
        (await DansUneRequeteAsync(i => i.PreparerReinitialisationAsync(
            email, Maintenant, expireLe ?? Maintenant.AddHours(1), Maintenant.AddMinutes(-2), default))).SingleOrDefault();

    private Task<string?> EmailAsync(string jeton) => DansUneRequeteAsync(i => i.EmailReinitialisationAsync(jeton, default));

    [Fact]
    public async Task Le_lien_remplace_le_mot_de_passe_une_seule_fois_et_coupe_les_sessions()
    {
        (Guid id, string email) = await CompteAsync();
        string tampon = (await DansUneRequeteAsync(i => i.VerifierAsync(email, Ancien, default)))!.Tampon;
        string jeton = (await PreparerAsync(email.ToUpperInvariant()))!.Jeton;
        Assert.Equal(email, await EmailAsync(jeton));

        Resultat<string> resultat = await DansUneRequeteAsync(i => i.ReinitialiserParLienAsync(jeton, Nouveau, default));

        Assert.Equal(email, resultat.Valeur);
        Assert.Null(await DansUneRequeteAsync(i => i.VerifierAsync(email, Ancien, default)));
        Assert.NotNull(await DansUneRequeteAsync(i => i.VerifierAsync(email, Nouveau, default)));
        Assert.False(await DansUneRequeteAsync(i => i.JetonEncoreValideAsync(id, tampon, default)));
        Assert.Null(await EmailAsync(jeton));
        Assert.False((await DansUneRequeteAsync(i => i.ReinitialiserParLienAsync(jeton, "Autre2027!!", default))).EstSucces);
    }

    [Fact]
    public async Task Le_jeton_n_est_pas_garde_en_clair_dans_la_base()
    {
        (Guid id, string email) = await CompteAsync();
        string jeton = (await PreparerAsync(email))!.Jeton;

        await using ShwoDbContext db = postgres.NouveauContexteSansCentre();
        Utilisateur utilisateur = db.Users.Single(u => u.Id == id);

        Assert.NotEqual(jeton, utilisateur.ReinitialisationEmpreinte);
        Assert.Equal(64, utilisateur.ReinitialisationEmpreinte!.Length);
    }

    [Fact]
    public async Task Un_compte_bloque_apres_cinq_echecs_est_debloque_par_le_lien()
    {
        (_, string email) = await CompteAsync();
        for (int i = 0; i < 5; i++)
        {
            await DansUneRequeteAsync(s => s.VerifierAsync(email, "Faux-2026!!", default));
        }

        Assert.Null(await DansUneRequeteAsync(i => i.VerifierAsync(email, Ancien, default)));

        string jeton = (await PreparerAsync(email))!.Jeton;
        await DansUneRequeteAsync(i => i.ReinitialiserParLienAsync(jeton, Nouveau, default));

        Assert.NotNull(await DansUneRequeteAsync(i => i.VerifierAsync(email, Nouveau, default)));
    }

    [Fact]
    public async Task Un_lien_expire_ne_vaut_plus_rien()
    {
        (_, string email) = await CompteAsync();
        string jeton = (await PreparerAsync(email, Maintenant.AddMinutes(-1)))!.Jeton;

        Assert.Null(await EmailAsync(jeton));
        Assert.False((await DansUneRequeteAsync(i => i.ReinitialiserParLienAsync(jeton, Nouveau, default))).EstSucces);
    }

    [Fact]
    public async Task Un_mot_de_passe_trop_faible_est_refuse_et_le_lien_reste_valable()
    {
        (_, string email) = await CompteAsync();
        string jeton = (await PreparerAsync(email))!.Jeton;

        Resultat<string> resultat = await DansUneRequeteAsync(i => i.ReinitialiserParLienAsync(jeton, "SansSpecial2027", default));

        Assert.Contains("caractère spécial", resultat.Erreur!.Message);
        Assert.NotNull(await EmailAsync(jeton));
    }

    [Fact]
    public async Task Une_seconde_demande_trop_rapprochee_ne_donne_pas_de_nouveau_lien()
    {
        (_, string email) = await CompteAsync();
        string jeton = (await PreparerAsync(email))!.Jeton;

        Assert.Null(await PreparerAsync(email));
        Assert.NotNull(await EmailAsync(jeton));
    }

    [Fact]
    public async Task Un_compte_inconnu_ou_desactive_n_a_pas_de_lien()
    {
        (Guid id, string email) = await CompteAsync();
        await DansUneRequeteAsync(async i =>
        {
            await i.DefinirActifAsync(id, false, default);
            return true;
        });

        Assert.Null(await PreparerAsync(email));
        Assert.Null(await PreparerAsync("personne@shwo.cm"));
    }

    [Fact]
    public async Task Changer_l_adresse_du_compte_eteint_le_lien_parti_a_l_ancienne()
    {
        (Guid id, string email) = await CompteAsync();
        string jeton = (await PreparerAsync(email))!.Jeton;

        await DansUneRequeteAsync(i => i.ChangerEmailAsync(id, $"{Guid.NewGuid():N}@gmail.com", default));

        Assert.Null(await EmailAsync(jeton));
    }

    [Fact]
    public async Task Changer_son_mot_de_passe_autrement_eteint_le_lien()
    {
        (Guid id, string email) = await CompteAsync();
        string jeton = (await PreparerAsync(email))!.Jeton;

        await DansUneRequeteAsync(i => i.ChangerMotDePasseAsync(id, Ancien, Nouveau, default));

        Assert.Null(await EmailAsync(jeton));
    }
}
