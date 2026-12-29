using Microsoft.Extensions.Logging.Abstractions;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Tests;

/// <summary>J14 : le directeur gère les comptes après leur création, et chacun change son mot de passe.</summary>
public class ComptesTests
{
    private readonly FauxServiceIdentite _identite = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bonapriso = Site.Creer("Bonapriso", "Douala");
    private readonly FauxServiceIdentite.Compte _directeur;
    private readonly FauxServiceIdentite.Compte _awa;

    public ComptesTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bonapriso);
        _directeur = Ajouter("dir@shwo.cm", Roles.Directeur, null);
        _awa = Ajouter("awa@shwo.cm", Roles.Secretaire, _akwa.Id);
    }

    private FauxServiceIdentite.Compte Ajouter(string email, string role, Guid? siteId)
    {
        FauxServiceIdentite.Compte compte = new(Guid.NewGuid(), email, "MotDePasse1", role, siteId);
        _identite.Comptes.Add(compte);
        return compte;
    }

    private ChangerActivationCompte Activation() => new(_identite, FauxForfait.SansLimite(), NullLogger<ChangerActivationCompte>.Instance);

    private ChangerRoleCompte Role() => new(_identite, _sites, NullLogger<ChangerRoleCompte>.Instance);

    private SeConnecter Connecter() => new(_identite, new FauxGenerateurJeton(), NullLogger<SeConnecter>.Instance);

    [Fact]
    public async Task Un_compte_desactive_ne_peut_plus_se_connecter_et_son_jeton_est_refuse()
    {
        string ancienTampon = _awa.Tampon;

        Resultat<CompteDto> resultat = await Activation().DesactiverAsync(new ActivationCompteCommande(_awa.Id, _directeur.Id));

        Assert.False(resultat.Valeur!.Actif);
        Assert.False(await _identite.JetonEncoreValideAsync(_awa.Id, ancienTampon, CancellationToken.None));
        Resultat<Jeton> connexion = await Connecter().ExecuterAsync(new ConnexionCommande("awa@shwo.cm", "MotDePasse1"));
        Assert.Equal("E-mail ou mot de passe incorrect.", connexion.Erreur!.Message);
    }

    [Fact]
    public async Task Un_compte_reactive_peut_se_reconnecter()
    {
        await Activation().DesactiverAsync(new ActivationCompteCommande(_awa.Id, _directeur.Id));

        Resultat<CompteDto> resultat = await Activation().ReactiverAsync(new ActivationCompteCommande(_awa.Id, _directeur.Id));

        Assert.True(resultat.Valeur!.Actif);
        Assert.True((await Connecter().ExecuterAsync(new ConnexionCommande("awa@shwo.cm", "MotDePasse1"))).EstSucces);
    }

    [Fact]
    public async Task Le_directeur_ne_peut_pas_se_desactiver_lui_meme()
    {
        Resultat<CompteDto> resultat = await Activation().DesactiverAsync(new ActivationCompteCommande(_directeur.Id, _directeur.Id));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.True(_directeur.Actif);
    }

    [Fact]
    public async Task Desactiver_un_compte_inconnu_renvoie_introuvable()
    {
        Resultat<CompteDto> resultat = await Activation().DesactiverAsync(new ActivationCompteCommande(Guid.NewGuid(), _directeur.Id));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Une_secretaire_mutee_change_de_site_et_son_ancien_jeton_est_refuse()
    {
        string ancienTampon = _awa.Tampon;

        Resultat<CompteDto> resultat = await Role().ExecuterAsync(
            new ChangerRoleCompteCommande(_awa.Id, "secretaire", _bonapriso.Id, _directeur.Id));

        Assert.Equal(new CompteDto(_awa.Id, "awa@shwo.cm", Roles.Secretaire, _bonapriso.Id, true), resultat.Valeur);
        Assert.False(await _identite.JetonEncoreValideAsync(_awa.Id, ancienTampon, CancellationToken.None));
    }

    [Fact]
    public async Task Un_compte_promu_directeur_perd_son_site()
    {
        Resultat<CompteDto> resultat = await Role().ExecuterAsync(
            new ChangerRoleCompteCommande(_awa.Id, Roles.Directeur, _akwa.Id, _directeur.Id));

        Assert.Null(resultat.Valeur!.SiteId);
    }

    [Theory]
    [InlineData("Comptable", true, "saisie-invalide")]
    [InlineData("Enseignant", false, "saisie-invalide")]
    public async Task Un_role_inconnu_ou_sans_site_est_refuse(string role, bool avecSite, string code)
    {
        Resultat<CompteDto> resultat = await Role().ExecuterAsync(
            new ChangerRoleCompteCommande(_awa.Id, role, avecSite ? _akwa.Id : null, _directeur.Id));

        Assert.Equal(code, resultat.Erreur!.Code);
        Assert.Equal(Roles.Secretaire, _awa.Role);
    }

    [Fact]
    public async Task Un_site_inconnu_est_refuse_au_changement_de_role()
    {
        Resultat<CompteDto> resultat = await Role().ExecuterAsync(
            new ChangerRoleCompteCommande(_awa.Id, Roles.Enseignant, Guid.NewGuid(), _directeur.Id));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Le_directeur_ne_peut_pas_changer_son_propre_role()
    {
        Resultat<CompteDto> resultat = await Role().ExecuterAsync(
            new ChangerRoleCompteCommande(_directeur.Id, Roles.Enseignant, _akwa.Id, _directeur.Id));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal(Roles.Directeur, _directeur.Role);
    }

    [Fact]
    public async Task Le_directeur_reinitialise_un_mot_de_passe_oublie()
    {
        Resultat<CompteDto> resultat = await new ReinitialiserMotDePasse(_identite, NullLogger<ReinitialiserMotDePasse>.Instance)
            .ExecuterAsync(new ReinitialiserMotDePasseCommande(_awa.Id, "Provisoire2026"));

        Assert.True(resultat.EstSucces);
        Assert.True((await Connecter().ExecuterAsync(new ConnexionCommande("awa@shwo.cm", "Provisoire2026"))).EstSucces);
        Assert.False((await Connecter().ExecuterAsync(new ConnexionCommande("awa@shwo.cm", "MotDePasse1"))).EstSucces);
    }

    [Fact]
    public async Task Un_mot_de_passe_reinitialise_trop_faible_est_refuse()
    {
        Resultat<CompteDto> resultat = await new ReinitialiserMotDePasse(_identite, NullLogger<ReinitialiserMotDePasse>.Instance)
            .ExecuterAsync(new ReinitialiserMotDePasseCommande(_awa.Id, "court"));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Equal("MotDePasse1", _awa.MotDePasse);
    }

    [Fact]
    public async Task Chacun_change_son_mot_de_passe_et_recoit_un_nouveau_jeton()
    {
        string ancienTampon = _awa.Tampon;

        Resultat<Jeton> resultat = await new ChangerMonMotDePasse(_identite, new FauxGenerateurJeton(), NullLogger<ChangerMonMotDePasse>.Instance)
            .ExecuterAsync(new ChangerMonMotDePasseCommande(_awa.Id, "MotDePasse1", "NouveauSecret9"));

        Assert.Equal("jeton-de-awa@shwo.cm-Secretaire", resultat.Valeur!.Valeur);
        Assert.Equal("NouveauSecret9", _awa.MotDePasse);
        Assert.False(await _identite.JetonEncoreValideAsync(_awa.Id, ancienTampon, CancellationToken.None));
        Assert.True(await _identite.JetonEncoreValideAsync(_awa.Id, _awa.Tampon, CancellationToken.None));
    }

    [Fact]
    public async Task Changer_son_mot_de_passe_exige_le_bon_ancien_mot_de_passe()
    {
        Resultat<Jeton> resultat = await new ChangerMonMotDePasse(_identite, new FauxGenerateurJeton(), NullLogger<ChangerMonMotDePasse>.Instance)
            .ExecuterAsync(new ChangerMonMotDePasseCommande(_awa.Id, "Mauvais12345", "NouveauSecret9"));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Equal("MotDePasse1", _awa.MotDePasse);
    }

    [Fact]
    public async Task Chacun_corrige_son_nom_et_recoit_un_nouveau_jeton()
    {
        Resultat<Jeton> resultat = await new ChangerMonNom(_identite, new FauxGenerateurJeton())
            .ExecuterAsync(new ChangerMonNomCommande(_awa.Id, "  Awa   Marie ", " Ngo "));

        Assert.True(resultat.EstSucces);
        Assert.Equal(("Awa Marie", "Awa Marie Ngo"), (_awa.Prenom, _awa.Nom));
    }

    [Theory]
    [InlineData("", "Ngo", "Saisissez votre prénom.")]
    [InlineData("Awa", "  ", "Saisissez votre nom.")]
    public async Task Un_nom_vide_est_refuse(string prenom, string nom, string message)
    {
        Resultat<Jeton> resultat = await new ChangerMonNom(_identite, new FauxGenerateurJeton())
            .ExecuterAsync(new ChangerMonNomCommande(_awa.Id, prenom, nom));

        Assert.Equal(message, resultat.Erreur!.Message);
        Assert.Null(_awa.Prenom);
    }
}
