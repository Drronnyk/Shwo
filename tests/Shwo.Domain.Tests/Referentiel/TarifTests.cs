using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Referentiel;

public class TarifTests
{
    private static readonly Guid AnglaisId = Guid.NewGuid();
    private static readonly Guid AkwaId = Guid.NewGuid();

    [Fact]
    public void Un_tarif_est_cree_avec_sa_langue_son_site_son_niveau_et_sa_mensualite()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, AkwaId, Niveau.B1, Montant.Creer(25_000m));

        Assert.Equal(AnglaisId, tarif.LangueId);
        Assert.Equal(AkwaId, tarif.SiteId);
        Assert.Equal(Niveau.B1, tarif.Niveau);
        Assert.Equal(Montant.Creer(25_000m), tarif.Mensualite);
    }

    [Fact]
    public void Une_mensualite_a_zero_est_refusee()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Tarif.Creer(AnglaisId, AkwaId, Niveau.A1, Montant.Zero));

        Assert.Contains("strictement positive", exception.Message);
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
    public void Une_mensualite_absente_est_refusee()
    {
        Assert.Throws<ArgumentNullException>(() => Tarif.Creer(AnglaisId, AkwaId, Niveau.A1, null!));
    }

    [Fact]
    public void Modifier_la_mensualite_change_le_prix()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, AkwaId, Niveau.B1, Montant.Creer(25_000m));

        tarif.ModifierMensualite(Montant.Creer(30_000m));

        Assert.Equal(Montant.Creer(30_000m), tarif.Mensualite);
    }

    [Fact]
    public void Modifier_avec_une_mensualite_a_zero_est_refuse_et_garde_l_ancien_prix()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, AkwaId, Niveau.B1, Montant.Creer(25_000m));

        Assert.Throws<ArgumentException>(() => tarif.ModifierMensualite(Montant.Zero));
        Assert.Equal(Montant.Creer(25_000m), tarif.Mensualite);
    }
}
