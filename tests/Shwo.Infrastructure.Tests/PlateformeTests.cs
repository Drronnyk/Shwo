using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Npgsql;
using Shwo.Application;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Centres;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Identite;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// L'administration de la plateforme et l'unicité des e-mails, avec la vraie base PostgreSQL :
/// les lectures qui passent par-dessus le filtre de centre, l'index partiel, la suspension d'un centre.
/// </summary>
public sealed class PlateformeTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>, IDisposable
{
    private const string Cle = "une-cle-de-test-assez-longue-pour-hmac-sha256";

    /// <summary>Le premier forfait posé par la migration.</summary>
    private static readonly SaisieAbonnement Essentiel =
        new(Guid.Parse("019b5000-0000-7000-8000-000000000001"), new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31));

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
        services.AddScoped<ICentreCourant>(_ => new CentreFixe(centreId));
        services.AddSingleton<IEnvoyeurEmail, SansEnvoi>();
        services.AddSingleton<ILiensFront, LiensDeTest>();
        return services.BuildServiceProvider();
    }

    public void Dispose() => _services.Dispose();

    private sealed class SansEnvoi : IEnvoyeurEmail
    {
        public Task<bool> EnvoyerAsync(MessageEmail message, CancellationToken ct) => Task.FromResult(true);
    }

    private sealed class LiensDeTest : ILiensFront
    {
        public string CreerMotDePasse(string jeton) => jeton;

        public string ReinitialiserMotDePasse(string jeton) => jeton;
    }

    /// <summary>Un nouveau centre dont le directeur a activé son compte avec ce mot de passe.</summary>
    private async Task<Guid> CentreActiveAsync(string email, string motDePasse)
    {
        Resultat<CentreCree> cree = await DansUneRequeteAsync(sp => sp.GetRequiredService<CreerCentre>()
            .ExecuterAsync(new CreerCentreCommande("Goethe Douala", email, Essentiel)));
        Assert.True(cree.EstSucces, cree.Erreur?.Message);

        DateTimeOffset maintenant = DateTimeOffset.UtcNow;
        string jeton = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .PreparerInvitationAsync(cree.Valeur!.DirecteurId, maintenant, maintenant.AddHours(1), CancellationToken.None));
        Resultat<bool> acceptee = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .AccepterInvitationAsync(jeton, motDePasse, "Awa Ndongo", CancellationToken.None));
        Assert.True(acceptee.EstSucces, acceptee.Erreur?.Message);
        return cree.Valeur!.CentreId;
    }

    private async Task<T> DansUneRequeteAsync<T>(Func<IServiceProvider, Task<T>> action)
    {
        await using AsyncServiceScope portee = _services.CreateAsyncScope();
        return await action(portee.ServiceProvider);
    }

    private static string EmailUnique() => $"{Guid.NewGuid():N}@shwo.cm";

    /// <summary>Un autre centre, avec un site et un apprenant qui porte cette adresse.</summary>
    private async Task<(Centre Centre, Apprenant Apprenant)> AutreCentreAvecUnApprenantAsync(string? email)
    {
        Centre autre = Centre.Creer($"Autre {Guid.NewGuid():N}", DateTimeOffset.UtcNow);
        await using (ShwoDbContext db = postgres.NouveauContexteSansCentre())
        {
            db.Centres.Add(autre);
            await db.SaveChangesAsync();
        }

        Site site = Site.Creer($"Site {Guid.NewGuid():N}", "Yaoundé");
        Apprenant apprenant;
        await using (ShwoDbContext db = postgres.NouveauContexte(autre.Id))
        {
            db.Sites.Add(site);
            apprenant = Apprenant.Creer("Eto", "Paul", Telephone.Creer("699001122"), email, LangueInterface.Francais, site.Id);
            db.Apprenants.Add(apprenant);
            await db.SaveChangesAsync();
        }

        return (autre, apprenant);
    }

    // ---------- Le dépôt de la plateforme ----------

    [Fact]
    public async Task Le_depot_de_la_plateforme_voit_tous_les_centres_et_compte_leurs_sites_et_apprenants()
    {
        (Centre autre, _) = await AutreCentreAvecUnApprenantAsync(null);

        // Depuis une requête du centre de test : le filtre de centre ne doit pas cacher les autres.
        IReadOnlyList<CentrePlateformeDto> centres = await DansUneRequeteAsync(sp =>
            sp.GetRequiredService<IPlateformeDepot>().ListerCentresAsync(new DateOnly(2027, 1, 24), CancellationToken.None));

        Assert.Contains(centres, c => c.Id == postgres.CentreDeTest);
        CentrePlateformeDto vu = Assert.Single(centres, c => c.Id == autre.Id);
        Assert.Equal((autre.Nom, true, 1, 1), (vu.Nom, vu.Actif, vu.NombreSites, vu.NombreApprenants));
    }

    [Fact]
    public async Task La_liste_montre_l_invitation_tant_que_le_directeur_ne_l_a_pas_acceptee()
    {
        string enAttente = EmailUnique();
        Guid invite = (await DansUneRequeteAsync(sp => sp.GetRequiredService<CreerCentre>()
            .ExecuterAsync(new CreerCentreCommande("Goethe Douala", enAttente, Essentiel)))).Valeur!.CentreId;
        Guid active = await CentreActiveAsync(EmailUnique(), "Directrice2026!");

        IReadOnlyList<CentrePlateformeDto> centres = await DansUneRequeteAsync(sp =>
            sp.GetRequiredService<IPlateformeDepot>().ListerCentresAsync(new DateOnly(2027, 1, 24), CancellationToken.None));

        Assert.Equal(enAttente, centres.Single(c => c.Id == invite).InvitationDirecteur!.Email);
        Assert.Null(centres.Single(c => c.Id == active).InvitationDirecteur);
    }

    [Fact]
    public async Task Seuls_les_administrateurs_actifs_de_la_plateforme_recoivent_les_demandes_de_demo()
    {
        string administrateur = EmailUnique();
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Users.AddRange(
                Compte(administrateur, estAdministrateur: true, actif: true),
                Compte(EmailUnique(), estAdministrateur: true, actif: false),
                Compte(EmailUnique(), estAdministrateur: false, actif: true));
            await db.SaveChangesAsync();
        }

        IReadOnlyList<string> adresses = await DansUneRequeteAsync(sp =>
            sp.GetRequiredService<IPlateformeDepot>().ListerEmailsAdministrateursAsync(CancellationToken.None));

        Assert.Equal([administrateur], adresses);

        Utilisateur Compte(string email, bool estAdministrateur, bool actif) => new()
        {
            Id = Guid.CreateVersion7(), UserName = email, NormalizedUserName = email.ToUpperInvariant(),
            Email = email, NormalizedEmail = email.ToUpperInvariant(), CentreId = postgres.CentreDeTest,
            EstAdministrateurPlateforme = estAdministrateur, Actif = actif,
        };
    }

    // ---------- L'unicité des e-mails ----------

    [Fact]
    public async Task La_recherche_d_adresse_trouve_un_apprenant_d_un_autre_centre_sans_tenir_compte_de_la_casse()
    {
        string email = EmailUnique();
        (Centre autre, Apprenant paul) = await AutreCentreAvecUnApprenantAsync(email);

        IReadOnlyList<UsageEmail> usages = await DansUneRequeteAsync(sp =>
            sp.GetRequiredService<IUniciteEmail>().UsagesAsync($"  {email.ToUpperInvariant()} ", CancellationToken.None));

        UsageEmail usage = Assert.Single(usages);
        Assert.Equal((NatureUsageEmail.Apprenant, paul.Id, autre.Id), (usage.Nature, usage.Id, usage.CentreId));
    }

    [Fact]
    public async Task La_recherche_d_adresse_trouve_aussi_le_personnel_et_les_comptes()
    {
        string email = EmailUnique();
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        MembrePersonnel esther;
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            esther = MembrePersonnel.Creer(
                "Ngo", "Esther", Telephone.Creer("677000111"), email, RolePersonnel.Secretaire, site.Id, [], DateTimeOffset.UtcNow);
            db.MembresPersonnel.Add(esther);
            await db.SaveChangesAsync();
        }

        Resultat<Guid> compte = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .CreerAsync(email, "MotDePasse1!", Application.Securite.Roles.Secretaire, site.Id, CancellationToken.None));

        IReadOnlyList<UsageEmail> usages = await DansUneRequeteAsync(sp =>
            sp.GetRequiredService<IUniciteEmail>().UsagesAsync(email, CancellationToken.None));

        Assert.Equal(2, usages.Count);
        Assert.Contains(usages, u => u.Nature == NatureUsageEmail.MembrePersonnel && u.Id == esther.Id);
        Assert.Contains(usages, u => u.Nature == NatureUsageEmail.Compte && u.Id == compte.Valeur && u.CentreId == postgres.CentreDeTest);
    }

    [Fact]
    public async Task L_index_partiel_accepte_plusieurs_apprenants_sans_adresse_mais_refuse_deux_fois_la_meme()
    {
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        string email = EmailUnique();
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            db.Apprenants.Add(Apprenant.Creer("Sans", "Adresse", Telephone.Creer("677000001"), null, LangueInterface.Francais, site.Id));
            db.Apprenants.Add(Apprenant.Creer("Sans", "Adresse", Telephone.Creer("677000002"), null, LangueInterface.Francais, site.Id));
            db.Apprenants.Add(Apprenant.Creer("Avec", "Adresse", Telephone.Creer("677000003"), email, LangueInterface.Francais, site.Id));
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext doublon = postgres.NouveauContexte();
        doublon.Apprenants.Add(Apprenant.Creer("Copie", "Adresse", Telephone.Creer("677000004"), email, LangueInterface.Francais, site.Id));
        DbUpdateException erreur = await Assert.ThrowsAsync<DbUpdateException>(() => doublon.SaveChangesAsync());
        Assert.Equal(PostgresErrorCodes.UniqueViolation, Assert.IsType<PostgresException>(erreur.InnerException).SqlState);
    }

    [Fact]
    public async Task La_base_accepte_la_meme_adresse_dans_deux_centres()
    {
        string email = EmailUnique();
        await AutreCentreAvecUnApprenantAsync(email);
        await AutreCentreAvecUnApprenantAsync(email);

        Assert.Equal(2, (await DansUneRequeteAsync(sp =>
            sp.GetRequiredService<IUniciteEmail>().UsagesAsync(email, CancellationToken.None))).Count);
    }

    [Fact]
    public async Task La_recherche_d_adresse_reconnait_un_directeur()
    {
        string email = EmailUnique();
        await CentreActiveAsync(email, "Directrice2026!");

        Assert.True(Assert.Single(await DansUneRequeteAsync(sp =>
            sp.GetRequiredService<IUniciteEmail>().UsagesAsync(email, CancellationToken.None))).EstDirecteur);
    }

    // ---------- L'administrateur et les centres suspendus ----------

    [Fact]
    public async Task Le_directeur_d_un_nouveau_centre_rejoint_ce_centre_sans_etre_administrateur()
    {
        string email = EmailUnique();
        Guid centreId = await CentreActiveAsync(email, "Directrice2026!");

        IdentiteVerifiee? directrice = await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .VerifierAsync(email, "Directrice2026!", CancellationToken.None));

        Assert.Equal(centreId, directrice!.Utilisateur.CentreId);
        Assert.False(directrice.Utilisateur.EstAdministrateurPlateforme);
        string jeton = _services.GetRequiredService<IGenerateurJeton>().Generer(directrice).Valeur;
        Assert.False(new JsonWebToken(jeton).TryGetClaim(GenerateurJeton.RevendicationAdministrateurPlateforme, out _));
    }

    [Fact]
    public async Task Un_compte_refuse_par_identity_ne_laisse_aucun_centre_en_base()
    {
        // La même transaction que CreerCentre : le centre est enregistré, puis Identity refuse le mot de passe.
        string nom = $"Centre raté {Guid.NewGuid():N}";
        Resultat<Guid> cree = await DansUneRequeteAsync(sp =>
        {
            IUniteDeTravail unite = sp.GetRequiredService<IUniteDeTravail>();
            return unite.EnTransactionAsync(async () =>
            {
                sp.GetRequiredService<IPlateformeDepot>().AjouterCentre(Centre.Creer(nom, DateTimeOffset.UtcNow));
                await unite.SauvegarderAsync(CancellationToken.None);
                return await sp.GetRequiredService<IServiceIdentite>()
                    .CreerAsync(EmailUnique(), "court", Application.Securite.Roles.Directeur, null, CancellationToken.None);
            }, CancellationToken.None);
        });

        Assert.Equal("saisie-invalide", cree.Erreur!.Code);
        await using ShwoDbContext db = postgres.NouveauContexteSansCentre();
        Assert.False(await db.Centres.AnyAsync(c => c.Nom == nom));
    }

    [Fact]
    public async Task Un_centre_suspendu_refuse_la_connexion_et_les_jetons_deja_emis()
    {
        string email = EmailUnique();
        Guid centreId = await CentreActiveAsync(email, "Directrice2026!");
        IdentiteVerifiee avant = (await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .VerifierAsync(email, "Directrice2026!", CancellationToken.None)))!;
        Assert.True(await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .JetonEncoreValideAsync(avant.Utilisateur.Id, avant.Tampon, CancellationToken.None)));

        Resultat<CentrePlateformeDto> suspendu = await DansUneRequeteAsync(sp => sp.GetRequiredService<ChangerEtatCentre>()
            .SuspendreAsync(centreId));
        Assert.False(suspendu.Valeur!.Actif);

        Assert.Null(await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .VerifierAsync(email, "Directrice2026!", CancellationToken.None)));
        Assert.False(await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .JetonEncoreValideAsync(avant.Utilisateur.Id, avant.Tampon, CancellationToken.None)));

        // Réactivé, le centre rend l'accès tel quel.
        await DansUneRequeteAsync(sp => sp.GetRequiredService<ChangerEtatCentre>().ReactiverAsync(centreId));
        Assert.NotNull(await DansUneRequeteAsync(sp => sp.GetRequiredService<IServiceIdentite>()
            .VerifierAsync(email, "Directrice2026!", CancellationToken.None)));
    }
}
