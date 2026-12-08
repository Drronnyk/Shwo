using Shwo.Domain.Referentiel;

namespace Shwo.Domain.Tests.Referentiel;

public class LangueTests
{
    [Fact]
    public void Une_langue_est_creee_avec_son_nom_et_son_code()
    {
        Langue langue = Langue.Creer("Anglais", "en");

        Assert.Equal("Anglais", langue.Nom);
        Assert.Equal("en", langue.Code);
    }

    [Theory]
    [InlineData("EN")]
    [InlineData(" En ")]
    public void Le_code_est_converti_en_minuscules(string code)
    {
        Langue langue = Langue.Creer("Anglais", code);

        Assert.Equal("en", langue.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("e")]
    [InlineData("eng")]
    [InlineData("e1")]
    [InlineData("é n")]
    public void Un_code_qui_n_a_pas_exactement_deux_lettres_est_refuse(string? code)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Langue.Creer("Anglais", code!));

        Assert.Contains("2 lettres", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Une_langue_sans_nom_est_refusee(string? nom)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Langue.Creer(nom!, "en"));

        Assert.Contains("nom de la langue", exception.Message);
    }

    [Fact]
    public void Un_nom_de_langue_trop_long_est_refuse()
    {
        string nomTropLong = new('a', Langue.LongueurMaxNom + 1);

        Assert.Throws<ArgumentException>(() => Langue.Creer(nomTropLong, "en"));
    }
}
