using Shwo.Domain.Referentiel;

namespace Shwo.Domain.Tests.Referentiel;

public class SiteTests
{
    [Fact]
    public void Un_site_est_cree_avec_son_nom_et_sa_ville()
    {
        Site site = Site.Creer("Douala Akwa", "Douala");

        Assert.Equal("Douala Akwa", site.Nom);
        Assert.Equal("Douala", site.Ville);
    }

    [Fact]
    public void Les_espaces_autour_du_nom_et_de_la_ville_sont_retires()
    {
        Site site = Site.Creer("  Yaoundé Bastos  ", "  Yaoundé ");

        Assert.Equal("Yaoundé Bastos", site.Nom);
        Assert.Equal("Yaoundé", site.Ville);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_site_sans_nom_est_refuse(string? nom)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Site.Creer(nom!, "Douala"));

        Assert.Contains("nom du site", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_site_sans_ville_est_refuse(string? ville)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Site.Creer("Douala Akwa", ville!));

        Assert.Contains("ville du site", exception.Message);
    }

    [Fact]
    public void Un_nom_de_site_trop_long_est_refuse()
    {
        string nomTropLong = new('a', Site.LongueurMaxNom + 1);

        ArgumentException exception = Assert.Throws<ArgumentException>(() => Site.Creer(nomTropLong, "Douala"));

        Assert.Contains("100 caractères", exception.Message);
    }

    [Fact]
    public void Un_nom_de_site_de_100_caracteres_est_accepte()
    {
        string nom = new('a', Site.LongueurMaxNom);

        Site site = Site.Creer(nom, "Douala");

        Assert.Equal(nom, site.Nom);
    }

    [Fact]
    public void Renommer_un_site_change_son_nom()
    {
        Site site = Site.Creer("Douala Akwa", "Douala");

        site.Renommer("  Douala Bonapriso ");

        Assert.Equal("Douala Bonapriso", site.Nom);
    }

    [Fact]
    public void Renommer_un_site_avec_un_nom_vide_est_refuse_et_garde_l_ancien_nom()
    {
        Site site = Site.Creer("Douala Akwa", "Douala");

        Assert.Throws<ArgumentException>(() => site.Renommer(" "));
        Assert.Equal("Douala Akwa", site.Nom);
    }

    [Fact]
    public void Modifier_un_site_change_son_nom_et_sa_ville()
    {
        Site site = Site.Creer("Douala Akwa", "Douala");

        site.Modifier(" Yaoundé Bastos ", " Yaoundé ");

        Assert.Equal("Yaoundé Bastos", site.Nom);
        Assert.Equal("Yaoundé", site.Ville);
    }

    [Fact]
    public void Modifier_un_site_avec_une_ville_vide_est_refuse_sans_changer_le_nom()
    {
        Site site = Site.Creer("Douala Akwa", "Douala");

        Assert.Throws<ArgumentException>(() => site.Modifier("Douala Bonapriso", " "));
        Assert.Equal("Douala Akwa", site.Nom);
        Assert.Equal("Douala", site.Ville);
    }
}
