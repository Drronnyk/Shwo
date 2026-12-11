using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Referentiel;

public class TarifTests
{
    private static readonly Guid AnglaisId = Guid.NewGuid();
    private static readonly Guid AkwaId = Guid.NewGuid();

    [Fact]
    public void Un_tarif_est_cree_avec_sa_langue_son_site_son_niveau_et_le_prix_du_niveau()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, AkwaId, Niveau.B1, Montant.Creer(25_000m));

        Assert.Equal(AnglaisId, tarif.LangueId);
        Assert.Equal(AkwaId, tarif.SiteId);
        Assert.Equal(Niveau.B1, tarif.Niveau);
        Assert.Equal(Montant.Creer(25_000m), tarif.Prix);
    }

    [Fact]
    public void Un_prix_a_zero_est_refuse()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Tarif.Creer(AnglaisId, AkwaId, Niveau.A1, Montant.Zero));

        Assert.Contains("strictement positif", exception.Message);
    }

    [Fact]
    public void Un_tarif_sans_langue_ou_sans_site_est_refuse()
    {
        ArgumentException sansLangue = Assert.Throws<ArgumentException>(
            () => Tarif.Creer(Guid.Empty, AkwaId, Niveau.A1, Montant.Creer(20_000m)));
        ArgumentException sansSite = Assert.Throws<ArgumentException>(
            () => Tarif.Creer(AnglaisId, Guid.Empty, Niveau.A1, Montant.Creer(20_000m)));

        Assert.Contains("langue du tarif", sansLangue.Message);
        Assert.Contains("site du tarif", sansSite.Message);
    }

    [Fact]
    public void Un_niveau_inconnu_est_refuse()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Tarif.Creer(AnglaisId, AkwaId, (Niveau)42, Montant.Creer(20_000m)));

        Assert.Contains("niveau", exception.Message);
    }

    [Fact]
    public void Un_prix_absent_est_refuse()
    {
        Assert.Throws<ArgumentNullException>(() => Tarif.Creer(AnglaisId, AkwaId, Niveau.A1, null!));
    }

    [Fact]
    public void Modifier_le_prix_le_change()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, AkwaId, Niveau.B1, Montant.Creer(25_000m));

        tarif.ModifierPrix(Montant.Creer(30_000m));

        Assert.Equal(Montant.Creer(30_000m), tarif.Prix);
    }

    [Fact]
    public void Modifier_avec_un_prix_a_zero_est_refuse_et_garde_l_ancien_prix()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, AkwaId, Niveau.B1, Montant.Creer(25_000m));

        Assert.Throws<ArgumentException>(() => tarif.ModifierPrix(Montant.Zero));
        Assert.Equal(Montant.Creer(25_000m), tarif.Prix);
    }
}
