using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shwo.Application;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// Le compte d'un membre invité, avec le vrai ASP.NET Core Identity : créé sans mot de passe, accepté une seule fois.
/// </summary>
public sealed class InvitationIdentiteTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>, IDisposable
{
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

    private async Task<(MembrePersonnel Membre, string Email)> MembreAsync()
    {
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        string email = $"{Guid.NewGuid():N}@shwo.cm";
        MembrePersonnel membre = MembrePersonnel.Creer(
            "Ndongo", "Awa", Telephone.Creer("677123456"), email, RolePersonnel.Secretaire, site.Id, [], Maintenant);
        await using ShwoDbContext db = postgres.NouveauContexte();
        db.Sites.Add(site);
        db.MembresPersonnel.Add(membre);
        await db.SaveChangesAsync();
        return (membre, email);
    }

    private async Task<(Guid CompteId, string Jeton, string Email)> InviterAsync(DateTimeOffset? expireLe = null)
    {
        (MembrePersonnel membre, string email) = await MembreAsync();
        Guid compteId = (await DansUneRequeteAsync(i => i.CreerCompteInviteAsync(email, Roles.Secretaire, membre.SiteId, membre.Id, default))).Valeur;
        string jeton = await DansUneRequeteAsync(i => i.PreparerInvitationAsync(compteId, Maintenant, expireLe ?? Maintenant.AddHours(72), default));
        return (compteId, jeton, email);
    }

    [Fact]
    public async Task Un_compte_invite_existe_lie_au_membre_mais_ne_peut_pas_se_connecter()
    {
        (MembrePersonnel membre, string email) = await MembreAsync();
        Resultat<Guid> creation = await DansUneRequeteAsync(i => i.CreerCompteInviteAsync(email, Roles.Secretaire, membre.SiteId, membre.Id, default));
        Assert.True(creation.EstSucces, creation.Erreur?.Message);

        CompteMembre? compte = await DansUneRequeteAsync(i => i.TrouverCompteDuMembreAsync(membre.Id, null, default));

        Assert.NotNull(compte);
        Assert.False(compte.MotDePasseDefini);
        Assert.Null(await DansUneRequeteAsync(i => i.VerifierAsync(email, string.Empty, default)));
    }

    [Fact]
    public async Task Le_jeton_n_est_pas_garde_en_clair_dans_la_base()
    {
        (Guid compteId, string jeton, _) = await InviterAsync();

        await using ShwoDbContext db = postgres.NouveauContexteSansCentre();
        string? empreinte = db.Users.Single(u => u.Id == compteId).InvitationEmpreinte;

        Assert.NotNull(empreinte);
        Assert.NotEqual(jeton, empreinte);
        Assert.Equal(64, empreinte.Length);
    }

    [Fact]
    public async Task Le_membre_pose_son_mot_de_passe_une_seule_fois_puis_se_connecte()
    {
        (Guid compteId, string jeton, string email) = await InviterAsync();
        await using ShwoDbContext db = postgres.NouveauContexteSansCentre();
        Guid? membreId = db.Users.Single(u => u.Id == compteId).MembrePersonnelId;
        Assert.Equal(new InvitationEnAttente(email, membreId), await DansUneRequeteAsync(i => i.TrouverInvitationAsync(jeton, default)));

        Resultat<bool> acceptation = await DansUneRequeteAsync(i => i.AccepterInvitationAsync(jeton, "Bienvenue2027!", null, default));

        Assert.True(acceptation.EstSucces, acceptation.Erreur?.Message);
        Assert.NotNull(await DansUneRequeteAsync(i => i.VerifierAsync(email, "Bienvenue2027!", default)));
        Assert.Null(await DansUneRequeteAsync(i => i.TrouverInvitationAsync(jeton, default)));
        Assert.False((await DansUneRequeteAsync(i => i.AccepterInvitationAsync(jeton, "Autre2027!!", null, default))).EstSucces);
    }

    [Fact]
    public async Task Un_jeton_expire_ne_vaut_plus_rien()
    {
        (_, string jeton, _) = await InviterAsync(expireLe: Maintenant.AddMinutes(-1));

        Assert.Null(await DansUneRequeteAsync(i => i.TrouverInvitationAsync(jeton, default)));
        Assert.False((await DansUneRequeteAsync(i => i.AccepterInvitationAsync(jeton, "Bienvenue2027!", null, default))).EstSucces);
    }

    [Fact]
    public async Task Renvoyer_l_invitation_eteint_l_ancien_lien()
    {
        (Guid compteId, string ancien, _) = await InviterAsync();

        string nouveau = await DansUneRequeteAsync(i => i.PreparerInvitationAsync(compteId, Maintenant, Maintenant.AddHours(72), default));

        Assert.Null(await DansUneRequeteAsync(i => i.TrouverInvitationAsync(ancien, default)));
        Assert.NotNull(await DansUneRequeteAsync(i => i.TrouverInvitationAsync(nouveau, default)));
    }

    [Theory]
    [InlineData("Court1!", "au moins 10 caractères")]
    [InlineData("SansSpecial2027", "caractère spécial")]
    [InlineData("sans-majuscule-2027", "majuscule")]
    [InlineData("SANS-MINUSCULE-2027", "minuscule")]
    [InlineData("Sans-Chiffre-Ici", "chiffre")]
    public async Task Le_mot_de_passe_respecte_toutes_les_regles(string motDePasse, string attendu)
    {
        (_, string jeton, _) = await InviterAsync();

        Resultat<bool> resultat = await DansUneRequeteAsync(i => i.AccepterInvitationAsync(jeton, motDePasse, null, default));

        Assert.Contains(attendu, resultat.Erreur!.Message);
        // Le lien reste valable : le membre corrige et recommence.
        Assert.NotNull(await DansUneRequeteAsync(i => i.TrouverInvitationAsync(jeton, default)));
    }

    [Fact]
    public async Task Un_compte_cree_avant_le_lien_fiche_compte_est_retrouve_par_l_adresse_de_la_fiche()
    {
        (MembrePersonnel membre, string email) = await MembreAsync();
        await DansUneRequeteAsync(i => i.CreerAsync(email, "Secretaire2026!", Roles.Secretaire, membre.SiteId, default));

        CompteMembre? compte = await DansUneRequeteAsync(i => i.TrouverCompteDuMembreAsync(membre.Id, email.ToUpperInvariant(), default));

        Assert.NotNull(compte);
        Assert.True(compte.MotDePasseDefini);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Un_compte_deja_actif_prend_le_nom_de_sa_fiche_a_la_connexion(bool lieALaFiche)
    {
        string email;
        if (lieALaFiche)
        {
            (_, string jeton, email) = await InviterAsync();
            await DansUneRequeteAsync(i => i.AccepterInvitationAsync(jeton, "Bienvenue2027!", null, default));
        }
        else
        {
            (MembrePersonnel membre, email) = await MembreAsync();
            await DansUneRequeteAsync(i => i.CreerAsync(email, "Bienvenue2027!", Roles.Secretaire, membre.SiteId, default));
        }

        UtilisateurConnecte connecte = (await DansUneRequeteAsync(i => i.VerifierAsync(email, "Bienvenue2027!", default)))!.Utilisateur;

        Assert.Equal(("Awa", "Awa Ndongo"), (connecte.Prenom, connecte.Nom));
    }

    [Fact]
    public async Task Changer_l_adresse_du_compte_change_aussi_l_identifiant_de_connexion()
    {
        (Guid compteId, string jeton, _) = await InviterAsync();
        string nouvelle = $"{Guid.NewGuid():N}@gmail.com";

        Assert.True((await DansUneRequeteAsync(i => i.ChangerEmailAsync(compteId, nouvelle, default))).EstSucces);
        await DansUneRequeteAsync(i => i.AccepterInvitationAsync(jeton, "Bienvenue2027!", null, default));

        Assert.NotNull(await DansUneRequeteAsync(i => i.VerifierAsync(nouvelle, "Bienvenue2027!", default)));
    }

    [Fact]
    public async Task Le_directeur_invite_donne_son_nom_qui_le_suit_ensuite_a_chaque_connexion()
    {
        string email = $"{Guid.NewGuid():N}@goethe.cm";
        Guid centreId = postgres.CentreDeTest;
        Guid id = (await DansUneRequeteAsync(i => i.CreerDirecteurInviteAsync(email, centreId, default))).Valeur;
        Assert.Equal(new DirecteurInvite(id, email), await DansUneRequeteAsync(i => i.TrouverDirecteurInviteAsync(centreId, default)));
        string jeton = await DansUneRequeteAsync(i => i.PreparerInvitationAsync(id, Maintenant, Maintenant.AddHours(72), default));

        Assert.Null((await DansUneRequeteAsync(i => i.TrouverInvitationAsync(jeton, default)))!.MembrePersonnelId);
        await DansUneRequeteAsync(i => i.AccepterInvitationAsync(jeton, "Bienvenue2027!", new NomPersonne("Awa", "Ndongo"), default));

        IdentiteVerifiee? connexion = await DansUneRequeteAsync(i => i.VerifierAsync(email, "Bienvenue2027!", default));
        Assert.Equal(
            ("Awa", "Awa Ndongo", Roles.Directeur),
            (connexion!.Utilisateur.Prenom, connexion.Utilisateur.Nom, connexion.Utilisateur.Role));
        Assert.Null(await DansUneRequeteAsync(i => i.TrouverDirecteurInviteAsync(centreId, default)));
    }
}
