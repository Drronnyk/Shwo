using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.ValueObjects;

/// <summary>Un point sur la carte : une latitude et une longitude, toujours ensemble et toujours possibles.</summary>
public class PositionGeographiqueTests
{
    [Fact]
    public void Une_position_garde_six_decimales_soit_une_dizaine_de_centimetres()
    {
        PositionGeographique akwa = PositionGeographique.Creer(4.05112349m, 9.70210051m);

        Assert.Equal((4.051123m, 9.702101m), (akwa.Latitude, akwa.Longitude));
    }

    [Theory]
    [InlineData(90, 180)]
    [InlineData(-90, -180)]
    public void Les_limites_du_globe_sont_acceptees(int latitude, int longitude)
    {
        PositionGeographique position = PositionGeographique.Creer(latitude, longitude);

        Assert.Equal((latitude, longitude), (position.Latitude, position.Longitude));
    }

    [Theory]
    [InlineData(90.1, 9.7, "latitude")]
    [InlineData(-90.1, 9.7, "latitude")]
    [InlineData(4.05, 180.1, "longitude")]
    [InlineData(4.05, -180.1, "longitude")]
    public void Hors_du_globe_la_position_est_refusee(double latitude, double longitude, string enCause)
    {
        ArgumentException erreur = Assert.Throws<ArgumentException>(
            () => PositionGeographique.Creer((decimal)latitude, (decimal)longitude));

        Assert.Contains(enCause, erreur.Message);
    }

    [Fact]
    public void Deux_positions_identiques_sont_egales()
    {
        Assert.Equal(PositionGeographique.Creer(4.05m, 9.7m), PositionGeographique.Creer(4.050000m, 9.7000001m));
    }
}
