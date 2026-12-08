using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests;

public class MontantTests
{
    [Fact]
    public void Un_montant_positif_entier_est_cree_avec_sa_valeur()
    {
        var montant = Montant.Creer(1500m);

        Assert.Equal(1500m, montant.Valeur);
    }

    [Fact]
    public void Un_montant_negatif_est_refuse()
    {
        var exception = Assert.Throws<ArgumentException>(() => Montant.Creer(-100m));

        Assert.Contains("négatif", exception.Message);
    }

    [Fact]
    public void Un_montant_avec_des_centimes_est_refuse()
    {
        var exception = Assert.Throws<ArgumentException>(() => Montant.Creer(100.50m));

        Assert.Contains("centimes", exception.Message);
    }

    [Fact]
    public void Un_montant_de_zero_est_autorise()
    {
        var montant = Montant.Creer(0m);

        Assert.Equal(0m, montant.Valeur);
    }

    [Fact]
    public void Montant_zero_vaut_zero()
    {
        Assert.Equal(0m, Montant.Zero.Valeur);
    }

    [Fact]
    public void Additionner_deux_montants_donne_leur_somme()
    {
        var somme = Montant.Creer(1000m) + Montant.Creer(500m);

        Assert.Equal(1500m, somme.Valeur);
    }

    [Theory]
    [InlineData(1000, 300, 700)]
    [InlineData(1000, 1000, 0)]
    public void Soustraire_un_montant_plus_petit_ou_egal_donne_la_difference(decimal a, decimal b, decimal attendu)
    {
        var difference = Montant.Creer(a) - Montant.Creer(b);

        Assert.Equal(attendu, difference.Valeur);
    }

    [Fact]
    public void Soustraire_un_montant_plus_grand_est_refuse()
    {
        var petit = Montant.Creer(300m);
        var grand = Montant.Creer(1000m);

        var exception = Assert.Throws<InvalidOperationException>(() => petit - grand);

        Assert.Contains("négatif", exception.Message);
    }

    [Fact]
    public void Un_montant_plus_grand_est_superieur_a_un_montant_plus_petit()
    {
        var petit = Montant.Creer(300m);
        var grand = Montant.Creer(1000m);

        Assert.True(grand > petit);
        Assert.False(petit > grand);
        Assert.True(petit < grand);
        Assert.False(grand < petit);
    }

    [Fact]
    public void Deux_montants_egaux_sont_superieurs_ou_egaux_et_inferieurs_ou_egaux()
    {
        var a = Montant.Creer(500m);
        var b = Montant.Creer(500m);
        var plusGrand = Montant.Creer(800m);

        Assert.True(a >= b);
        Assert.True(a <= b);
        Assert.True(plusGrand >= a);
        Assert.False(plusGrand <= a);
    }

    [Fact]
    public void Deux_montants_de_meme_valeur_sont_egaux()
    {
        var a = Montant.Creer(2500m);
        var b = Montant.Creer(2500m);

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Un_montant_est_immuable()
    {
        var proprietesModifiables = typeof(Montant)
            .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
            .Where(p => p.CanWrite);

        Assert.Empty(proprietesModifiables);
    }
}
