using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.ValueObjects;

public class TelephoneTests
{
    [Theory]
    [InlineData("677123456")]
    [InlineData("677 12 34 56")]
    [InlineData("677-12-34-56")]
    [InlineData("677.12.34.56")]
    [InlineData("237677123456")]
    [InlineData("+237 677 12 34 56")]
    [InlineData("  +237677123456 ")]
    public void Les_formats_courants_sont_normalises_au_format_international(string saisie)
    {
        Telephone telephone = Telephone.Creer(saisie);

        Assert.Equal("+237677123456", telephone.Valeur);
    }

    [Fact]
    public void Un_numero_fixe_commencant_par_2_est_accepte()
    {
        Telephone telephone = Telephone.Creer("233 42 12 34");

        Assert.Equal("+237233421234", telephone.Valeur);
    }

    [Theory]
    [InlineData("67712345")]
    [InlineData("6771234567")]
    [InlineData("577123456")]
    [InlineData("67712345a")]
    [InlineData("+33 6 12 34 56 78")]
    public void Un_numero_qui_n_est_pas_camerounais_est_refuse(string saisie)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Telephone.Creer(saisie));

        Assert.Contains("camerounais", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_numero_vide_est_refuse(string? saisie)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Telephone.Creer(saisie));

        Assert.Contains("obligatoire", exception.Message);
    }

    [Fact]
    public void Deux_saisies_differentes_du_meme_numero_sont_egales()
    {
        Assert.Equal(Telephone.Creer("677 12 34 56"), Telephone.Creer("+237677123456"));
    }
}
