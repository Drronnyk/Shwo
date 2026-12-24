namespace Shwo.Domain.ValueObjects;

/// <summary>Un point précis sur la carte, en degrés décimaux (WGS 84, le système du GPS et de Google Maps).</summary>
/// <remarks>
/// Latitude et longitude vont toujours ensemble : l'une sans l'autre ne désigne aucun lieu.
/// Six décimales suffisent (une dizaine de centimètres) ; au-delà, c'est du bruit.
/// </remarks>
public sealed record PositionGeographique
{
    public const int Decimales = 6;

    /// <summary>De -90 (pôle Sud) à 90 (pôle Nord). Douala est vers 4,05.</summary>
    public decimal Latitude { get; }

    /// <summary>De -180 à 180, positive à l'est de Greenwich. Douala est vers 9,70.</summary>
    public decimal Longitude { get; }

    private PositionGeographique(decimal latitude, decimal longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    public static PositionGeographique Creer(decimal latitude, decimal longitude)
    {
        if (latitude is < -90 or > 90)
        {
            throw new ArgumentException("La latitude doit être comprise entre -90 et 90 degrés.", nameof(latitude));
        }

        if (longitude is < -180 or > 180)
        {
            throw new ArgumentException("La longitude doit être comprise entre -180 et 180 degrés.", nameof(longitude));
        }

        return new PositionGeographique(Arrondir(latitude), Arrondir(longitude));
    }

    private static decimal Arrondir(decimal degres) => Math.Round(degres, Decimales, MidpointRounding.AwayFromZero);
}
