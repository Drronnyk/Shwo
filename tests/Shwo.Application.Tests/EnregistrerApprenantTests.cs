using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Tests;

public class EnregistrerApprenantTests
{
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly Site _douala = Site.Creer("Douala Akwa", "Douala");

    public EnregistrerApprenantTests() => _sites.Ajouter(_douala);

    private EnregistrerApprenant CasDUsage() => new(_apprenants, _sites, _uniteDeTravail, FauxPerimetre.Tous, new FausseUniciteEmail(), FauxForfait.SansLimite());

    private EnregistrerApprenantCommande Commande(string telephone = "677 12 34 56", Guid? siteId = null) =>
        new("Mbarga", "Aïcha", telephone, null, LangueInterface.Francais, siteId ?? _douala.Id);

    [Fact]
    public async Task Un_apprenant_est_enregistre_dans_son_site()
    {
        Resultat<ApprenantEnregistre> resultat = await CasDUsage().ExecuterAsync(Commande());

        Assert.True(resultat.EstSucces);
        Apprenant apprenant = Assert.Single(_apprenants.Apprenants);
        Assert.Equal(_douala.Id, apprenant.SiteId);
        Assert.False(resultat.Valeur!.TelephoneDejaConnu);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_numero_deja_connu_donne_un_avertissement_mais_enregistre_quand_meme()
    {
        await CasDUsage().ExecuterAsync(Commande("677123456"));

        Resultat<ApprenantEnregistre> resultat = await CasDUsage().ExecuterAsync(Commande("+237 677 12 34 56"));

        Assert.True(resultat.EstSucces);
        Assert.True(resultat.Valeur!.TelephoneDejaConnu);
        Assert.Equal(2, _apprenants.Apprenants.Count);
    }

    [Fact]
    public async Task Un_site_inconnu_est_refuse()
    {
        Resultat<ApprenantEnregistre> resultat = await CasDUsage().ExecuterAsync(Commande(siteId: Guid.NewGuid()));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Empty(_apprenants.Apprenants);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_regle_du_domaine_violee_remonte_en_exception_sans_rien_sauvegarder()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => CasDUsage().ExecuterAsync(Commande("123")));

        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }
}
