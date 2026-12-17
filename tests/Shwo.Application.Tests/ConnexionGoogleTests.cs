using Microsoft.Extensions.Logging.Abstractions;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;

namespace Shwo.Application.Tests;

public class ConnexionGoogleTests
{
    private readonly FauxServiceIdentite _identite = new();
    private readonly FauxVerificateurGoogle _google = new();

    private SeConnecterAvecGoogle Connecter() =>
        new(_google, _identite, new FauxGenerateurJeton(), NullLogger<SeConnecterAvecGoogle>.Instance);

    private FauxServiceIdentite.Compte Compte(string email, string role, bool administrateur = false)
    {
        FauxServiceIdentite.Compte compte = new(Guid.NewGuid(), email, "MotDePasse1!", role, null)
        {
            EstAdministrateurPlateforme = administrateur,
        };
        _identite.Comptes.Add(compte);
        return compte;
    }

    [Theory]
    [InlineData(Roles.Directeur)]
    [InlineData(Roles.Secretaire)]
    public async Task Un_directeur_ou_une_secretaire_se_connecte_avec_google(string role)
    {
        Compte("awa@shwo.cm", role);
        _google.Ajouter("jeton-google", new IdentiteGoogle("sujet-awa", "awa@shwo.cm", EmailVerifie: true));

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.True(resultat.EstSucces);
        Assert.Equal($"jeton-de-awa@shwo.cm-{role}", resultat.Valeur!.Valeur);
    }

    [Fact]
    public async Task La_premiere_connexion_lie_le_compte_google()
    {
        FauxServiceIdentite.Compte compte = Compte("awa@shwo.cm", Roles.Secretaire);
        _google.Ajouter("jeton-google", new IdentiteGoogle("sujet-awa", "awa@shwo.cm", EmailVerifie: true));

        await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.Equal("sujet-awa", compte.GoogleSujet);
    }

    [Fact]
    public async Task Un_compte_lie_se_connecte_meme_si_son_adresse_google_a_change()
    {
        FauxServiceIdentite.Compte compte = Compte("awa@shwo.cm", Roles.Secretaire);
        compte.GoogleSujet = "sujet-awa";
        _google.Ajouter("jeton-google", new IdentiteGoogle("sujet-awa", "awa.nouvelle@gmail.com", EmailVerifie: true));

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.True(resultat.EstSucces);
        Assert.Equal("jeton-de-awa@shwo.cm-Secretaire", resultat.Valeur!.Valeur);
    }

    [Fact]
    public async Task Un_compte_deja_lie_a_un_autre_compte_google_est_refuse()
    {
        FauxServiceIdentite.Compte compte = Compte("awa@shwo.cm", Roles.Secretaire);
        compte.GoogleSujet = "sujet-d-origine";
        _google.Ajouter("jeton-google", new IdentiteGoogle("autre-sujet", "awa@shwo.cm", EmailVerifie: true));

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.Equal("non-autorise", resultat.Erreur!.Code);
        Assert.Equal("sujet-d-origine", compte.GoogleSujet);
    }

    [Fact]
    public async Task Google_ne_cree_jamais_de_compte()
    {
        _google.Ajouter("jeton-google", new IdentiteGoogle("sujet-inconnu", "inconnu@gmail.com", EmailVerifie: true));

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.Equal("non-autorise", resultat.Erreur!.Code);
        Assert.Empty(_identite.Comptes);
    }

    [Theory]
    [InlineData(Roles.Enseignant)]
    [InlineData(Roles.Apprenant)]
    public async Task Les_autres_roles_gardent_le_mot_de_passe(string role)
    {
        FauxServiceIdentite.Compte compte = Compte("prof@shwo.cm", role);
        _google.Ajouter("jeton-google", new IdentiteGoogle("sujet-prof", "prof@shwo.cm", EmailVerifie: true));

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.Equal("interdit", resultat.Erreur!.Code);
        Assert.Null(compte.GoogleSujet); // rien n'est lié
    }

    [Fact]
    public async Task L_administrateur_de_la_plateforme_garde_le_mot_de_passe()
    {
        FauxServiceIdentite.Compte compte = Compte("admin@shwo.cm", Roles.Directeur, administrateur: true);
        _google.Ajouter("jeton-google", new IdentiteGoogle("sujet-admin", "admin@shwo.cm", EmailVerifie: true));

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.Equal("interdit", resultat.Erreur!.Code);
        Assert.Null(compte.GoogleSujet);
    }

    [Fact]
    public async Task Une_adresse_que_google_n_a_pas_verifiee_est_refusee()
    {
        FauxServiceIdentite.Compte compte = Compte("awa@shwo.cm", Roles.Secretaire);
        _google.Ajouter("jeton-google", new IdentiteGoogle("sujet-awa", "awa@shwo.cm", EmailVerifie: false));

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.Equal("non-autorise", resultat.Erreur!.Code);
        Assert.Null(compte.GoogleSujet);
    }

    [Fact]
    public async Task Un_compte_desactive_est_refuse()
    {
        FauxServiceIdentite.Compte compte = Compte("awa@shwo.cm", Roles.Secretaire);
        compte.Actif = false;
        _google.Ajouter("jeton-google", new IdentiteGoogle("sujet-awa", "awa@shwo.cm", EmailVerifie: true));

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande("jeton-google"));

        Assert.Equal("non-autorise", resultat.Erreur!.Code);
    }

    [Theory]
    [InlineData("jeton-falsifie")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Un_jeton_google_invalide_est_refuse(string? jeton)
    {
        Compte("awa@shwo.cm", Roles.Secretaire);

        Resultat<Jeton> resultat = await Connecter().ExecuterAsync(new ConnexionGoogleCommande(jeton!));

        Assert.Equal("non-autorise", resultat.Erreur!.Code);
    }
}
