namespace Shwo.Application.Common;

public static class HorlogeExtensions
{
    /// <summary>
    /// Fuseau horaire du Cameroun (Afrique centrale, UTC+1, sans heure d'été).
    /// Une date « du jour » dépend du fuseau : à 23 h 30 UTC, il est déjà demain à Douala.
    /// </summary>
    private static readonly TimeSpan DecalageCameroun = TimeSpan.FromHours(1);

    public static DateOnly AujourdHui(this TimeProvider horloge) =>
        DateOnly.FromDateTime(horloge.GetUtcNow().ToOffset(DecalageCameroun).DateTime);
}
