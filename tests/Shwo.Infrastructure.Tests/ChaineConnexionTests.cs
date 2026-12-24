using Npgsql;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

/// <summary>Neon donne une adresse « postgresql://… », Npgsql attend « Host=…;Username=… » : on accepte les deux.</summary>
public sealed class ChaineConnexionTests
{
    [Fact]
    public void Une_chaine_Npgsql_reste_inchangee()
    {
        const string chaine = "Host=localhost;Port=5432;Database=shwo;Username=shwo;Password=shwo_dev";

        Assert.Equal(chaine, ChaineConnexion.Normaliser(chaine));
    }

    [Theory]
    [InlineData("postgresql")]
    [InlineData("postgres")]
    public void Une_adresse_Neon_devient_une_chaine_Npgsql_chiffree_et_verifiee(string schema)
    {
        NpgsqlConnectionStringBuilder lue = Lire(
            $"  {schema}://ronny:secret@ep-test.eu-central-1.aws.neon.tech/shwo?sslmode=require&channel_binding=require\n");

        Assert.Equal("ep-test.eu-central-1.aws.neon.tech", lue.Host);
        Assert.Equal(5432, lue.Port);
        Assert.Equal("shwo", lue.Database);
        Assert.Equal("ronny", lue.Username);
        Assert.Equal("secret", lue.Password);
        Assert.Equal(SslMode.VerifyFull, lue.SslMode);
        Assert.Equal(ChannelBinding.Require, lue.ChannelBinding);
    }

    [Fact]
    public void Les_caracteres_speciaux_du_mot_de_passe_sont_decodes()
    {
        NpgsqlConnectionStringBuilder lue = Lire("postgresql://shwo:a%40b%3Bc%3Ad@localhost:5433/shwo");

        Assert.Equal("a@b;c:d", lue.Password);
        Assert.Equal(5433, lue.Port);
        Assert.Equal(SslMode.Prefer, lue.SslMode);
    }

    [Theory]
    [InlineData("postgresql://tres-secret")]
    [InlineData("postgresql://shwo:tres-secret@localhost")]
    public void Une_adresse_incomplete_est_refusee_sans_montrer_le_mot_de_passe(string adresse)
    {
        InvalidOperationException erreur = Assert.Throws<InvalidOperationException>(() => ChaineConnexion.Normaliser(adresse));

        Assert.DoesNotContain("tres-secret", erreur.ToString());
    }

    private static NpgsqlConnectionStringBuilder Lire(string adresse) => new(ChaineConnexion.Normaliser(adresse));
}
