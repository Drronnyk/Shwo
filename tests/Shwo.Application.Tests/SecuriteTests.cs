using Microsoft.Extensions.Logging.Abstractions;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Tests;

public class SecuriteTests
{
    private readonly FauxServiceIdentite _identite = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly Site _akwa = Site.Creer("Akwa", "Douala");

    public SecuriteTests() => _sites.Sites.Add(_akwa);

    private CreerUtilisateur Creer() => new(
        _identite, _sites, new FausseUniciteEmail(_identite), new FauxCentreCourant(Guid.NewGuid()), FauxForfait.SansLimite());

    private SeConnecter Connecter() => new(_identite, new FauxGenerateurJeton(), NullLogger<SeConnecter>.Instance);

    [Fact]
    public async Task Une_secretaire_est_creee_dans_son_site()
    {
        Resultat<Guid> resultat = await Creer().ExecuterAsync(
            new CreerUtilisateurCommande("  awa@shwo.cm ", "MotDePasse1!", "secretaire", _akwa.Id));

        Assert.True(resultat.EstSucces);
        FauxServiceIdentite.Compte compte = Assert.Single(_identite.Comptes);
        Assert.Equal("awa@shwo.cm", compte.Email);
        Assert.Equal(Roles.Secretaire, compte.Role); // la casse du rôle est normalisée
        Assert.Equal(_akwa.Id, compte.SiteId);
    }

    [Fact]
    public async Task Un_directeur_n_est_rattache_a_aucun_site()
    {
        await Creer().ExecuterAsync(new CreerUtilisateurCommande("dir@shwo.cm", "MotDePasse1!", "Directeur", _akwa.Id));

        Assert.Null(Assert.Single(_identite.Comptes).SiteId);
    }

    [Theory]
    [InlineData("Comptable")]
    [InlineData("")]
    public async Task Un_role_inconnu_est_refuse(string role)
    {
        Resultat<Guid> resultat = await Creer().ExecuterAsync(
            new CreerUtilisateurCommande("x@shwo.cm", "MotDePasse1!", role, _akwa.Id));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Empty(_identite.Comptes);
    }

    [Fact]
    public async Task Un_enseignant_sans_site_est_refuse()
    {
        Resultat<Guid> resultat = await Creer().ExecuterAsync(
            new CreerUtilisateurCommande("prof@shwo.cm", "MotDePasse1!", Roles.Enseignant, null));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Un_site_inconnu_est_refuse()
    {
        Resultat<Guid> resultat = await Creer().ExecuterAsync(
            new CreerUtilisateurCommande("prof@shwo.cm", "MotDePasse1!", Roles.Enseignant, Guid.NewGuid()));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Un_email_deja_utilise_est_refuse()
    {
        await Creer().ExecuterAsync(new CreerUtilisateurCommande("awa@shwo.cm", "MotDePasse1!", Roles.Directeur, null));

        Resultat<Guid> resultat = await Creer().ExecuterAsync(
            new CreerUtilisateurCommande("AWA@shwo.cm", "Autre1!", Roles.Directeur, null));

        Assert.Equal("conflit", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task La_connexion_renvoie_un_jeton()
    {
        await Creer().ExecuterAsync(new CreerUtilisateurCommande("dir@shwo.cm", "MotDePasse1!", Roles.Directeur, null));

        Resultat<ResultatConnexion> resultat = await Connecter().ExecuterAsync(new ConnexionCommande("dir@shwo.cm", "MotDePasse1!"));

        Assert.Equal("jeton-de-dir@shwo.cm-Directeur", resultat.Valeur!.Jeton!.Valeur);
    }

    [Theory]
    [InlineData("dir@shwo.cm", "mauvais")]
    [InlineData("inconnu@shwo.cm", "MotDePasse1!")]
    [InlineData("", "")]
    public async Task Des_identifiants_faux_donnent_le_meme_message(string email, string motDePasse)
    {
        await Creer().ExecuterAsync(new CreerUtilisateurCommande("dir@shwo.cm", "MotDePasse1!", Roles.Directeur, null));

        Resultat<ResultatConnexion> resultat = await Connecter().ExecuterAsync(new ConnexionCommande(email, motDePasse));

        Assert.Equal("non-autorise", resultat.Erreur!.Code);
        Assert.Equal("E-mail ou mot de passe incorrect.", resultat.Erreur.Message);
    }
}
