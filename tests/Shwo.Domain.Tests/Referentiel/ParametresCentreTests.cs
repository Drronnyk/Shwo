using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Referentiel;

public class ParametresCentreTests
{
    [Fact]
    public void Les_frais_d_inscription_du_centre_sont_nuls_au_depart()
    {
        Assert.Equal(Montant.Zero, ParametresCentre.Creer().FraisInscription);
    }

    [Fact]
    public void Le_directeur_fixe_les_frais_d_inscription_du_centre()
    {
        ParametresCentre parametres = ParametresCentre.Creer();

        parametres.ModifierFraisInscription(Montant.Creer(10_000m));

        Assert.Equal(Montant.Creer(10_000m), parametres.FraisInscription);
    }

    [Fact]
    public void Des_frais_absents_sont_refuses()
    {
        Assert.Throws<ArgumentNullException>(() => ParametresCentre.Creer().ModifierFraisInscription(null!));
    }
}
