using Shwo.Application.Common;
using Shwo.Application.Sites;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Tests;

public class CreerSiteTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    private CreerSite CasDUsage() => new(_sites, _uniteDeTravail, FauxForfait.SansLimite());

    [Fact]
    public async Task Un_nouveau_site_est_ajoute_et_sauvegarde()
    {
        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new CreerSiteCommande("Douala Akwa", "Douala"));

        Assert.True(resultat.EstSucces);
        Site site = Assert.Single(_sites.Sites);
        Assert.Equal(site.Id, resultat.Valeur);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Theory]
    [InlineData("Douala Akwa")]
    [InlineData("  douala akwa ")]
    public async Task Un_site_au_nom_deja_utilise_est_refuse_sans_rien_sauvegarder(string nom)
    {
        _sites.Ajouter(Site.Creer("Douala Akwa", "Douala"));

        Resultat<Guid> resultat = await CasDUsage().ExecuterAsync(new CreerSiteCommande(nom, "Douala"));

        Assert.False(resultat.EstSucces);
        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Single(_sites.Sites);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }
}
