using Shwo.Domain.Common;

namespace Shwo.Domain.Tests.Common;

public class EntiteTests
{
    private sealed class EntiteA : Entite;

    private sealed class EntiteB : Entite;

    [Fact]
    public void Une_nouvelle_entite_recoit_un_id_non_vide()
    {
        EntiteA entite = new();

        Assert.NotEqual(Guid.Empty, entite.Id);
    }

    [Fact]
    public void Deux_nouvelles_entites_ont_des_ids_differents()
    {
        Assert.NotEqual(new EntiteA().Id, new EntiteA().Id);
    }

    [Fact]
    public void Une_entite_est_egale_a_elle_meme()
    {
        EntiteA entite = new();

        Assert.True(entite.Equals(entite));
        Assert.Equal(entite.GetHashCode(), entite.GetHashCode());
    }

    [Fact]
    public void Deux_entites_distinctes_du_meme_type_ne_sont_pas_egales()
    {
        EntiteA premiere = new();
        EntiteA seconde = new();

        Assert.False(premiere == seconde);
        Assert.True(premiere != seconde);
    }

    [Fact]
    public void Deux_entites_de_types_differents_ne_sont_jamais_egales()
    {
        Entite a = new EntiteA();
        Entite b = new EntiteB();

        Assert.False(a.Equals(b));
    }

    [Fact]
    public void Une_entite_n_est_pas_egale_a_null()
    {
        EntiteA entite = new();

        Assert.False(entite.Equals(null));
        Assert.False(entite == null);
    }
}
