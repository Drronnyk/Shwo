using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Referentiel;

public class TarifTests
{
    private static readonly Guid AnglaisId = Guid.NewGuid();

    [Fact]
    public void Un_tarif_est_cree_avec_sa_langue_son_niveau_et_ses_montants()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, Niveau.B1, Montant.Creer(25_000m), Montant.Creer(10_000m));

        Assert.Equal(AnglaisId, tarif.LangueId);
        Assert.Equal(Niveau.B1, tarif.Niveau);
        Assert.Equal(Montant.Creer(25_000m), tarif.Mensualite);
        Assert.Equal(Montant.Creer(10_000m), tarif.FraisInscription);
    }

    [Fact]
    public void Des_frais_d_inscription_a_zero_sont_autorises()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, Niveau.A1, Montant.Creer(20_000m), Montant.Zero);

        Assert.Equal(Montant.Zero, tarif.FraisInscription);
    }

    [Fact]
    public void Une_mensualite_a_zero_est_refusee()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Tarif.Creer(AnglaisId, Niveau.A1, Montant.Zero, Montant.Zero));

        Assert.Contains("strictement positive", exception.Message);
    }

    [Fact]
    public void Un_tarif_sans_langue_est_refuse()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Tarif.Creer(Guid.Empty, Niveau.A1, Montant.Creer(20_000m), Montant.Zero));

        Assert.Contains("langue du tarif", exception.Message);
    }

    [Fact]
    public void Un_niveau_inconnu_est_refuse()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Tarif.Creer(AnglaisId, (Niveau)42, Montant.Creer(20_000m), Montant.Zero));

        Assert.Contains("niveau", exception.Message);
    }

    [Fact]
    public void Des_montants_absents_sont_refuses()
    {
        Assert.Throws<ArgumentNullException>(() => Tarif.Creer(AnglaisId, Niveau.A1, null!, Montant.Zero));
        Assert.Throws<ArgumentNullException>(() => Tarif.Creer(AnglaisId, Niveau.A1, Montant.Creer(1_000m), null!));
    }

    [Fact]
    public void Modifier_les_montants_change_la_mensualite_et_les_frais()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, Niveau.B1, Montant.Creer(25_000m), Montant.Creer(10_000m));

        tarif.ModifierMontants(Montant.Creer(30_000m), Montant.Creer(5_000m));

        Assert.Equal(Montant.Creer(30_000m), tarif.Mensualite);
        Assert.Equal(Montant.Creer(5_000m), tarif.FraisInscription);
    }

    [Fact]
    public void Modifier_avec_une_mensualite_a_zero_est_refuse_et_garde_les_anciens_montants()
    {
        Tarif tarif = Tarif.Creer(AnglaisId, Niveau.B1, Montant.Creer(25_000m), Montant.Creer(10_000m));

        Assert.Throws<ArgumentException>(() => tarif.ModifierMontants(Montant.Zero, Montant.Zero));
        Assert.Equal(Montant.Creer(25_000m), tarif.Mensualite);
        Assert.Equal(Montant.Creer(10_000m), tarif.FraisInscription);
    }
}
