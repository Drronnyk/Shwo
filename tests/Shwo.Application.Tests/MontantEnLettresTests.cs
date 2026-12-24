using Shwo.Application.Recus;

namespace Shwo.Application.Tests;

public class MontantEnLettresTests
{
    [Theory]
    [InlineData(0, "zéro franc CFA")]
    [InlineData(1, "un franc CFA")]
    [InlineData(21, "vingt et un francs CFA")]
    [InlineData(71, "soixante et onze francs CFA")]
    [InlineData(77, "soixante-dix-sept francs CFA")]
    [InlineData(80, "quatre-vingts francs CFA")]
    [InlineData(81, "quatre-vingt-un francs CFA")]
    [InlineData(91, "quatre-vingt-onze francs CFA")]
    [InlineData(200, "deux cents francs CFA")]
    [InlineData(999, "neuf cent quatre-vingt-dix-neuf francs CFA")]
    [InlineData(1_000, "mille francs CFA")]
    [InlineData(1_100, "mille cent francs CFA")]
    [InlineData(62_500, "soixante-deux mille cinq cents francs CFA")]
    [InlineData(80_000, "quatre-vingt mille francs CFA")]
    [InlineData(200_000, "deux cent mille francs CFA")]
    [InlineData(1_000_000, "un million de francs CFA")]
    [InlineData(80_000_000, "quatre-vingts millions de francs CFA")]
    [InlineData(2_350_075, "deux millions trois cent cinquante mille soixante-quinze francs CFA")]
    public void Un_montant_s_ecrit_en_francais_correct(int montant, string attendu)
    {
        Assert.Equal(attendu, MontantEnLettres.Francs(montant));
    }
}
