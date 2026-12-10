namespace Shwo.Domain.Referentiel;

/// <summary>
/// Un niveau proposé par une langue, avec sa durée en semaines (ex. A1 en 12 semaines).
/// Il appartient à la langue : il n'existe pas sans elle.
/// </summary>
public sealed class NiveauLangue
{
    /// <summary>Deux ans : au-delà, c'est sûrement une faute de frappe.</summary>
    public const int MaxSemaines = 104;

    public Niveau Niveau { get; private set; }

    public int DureeSemaines { get; private set; }

    private NiveauLangue(Niveau niveau, int dureeSemaines)
    {
        Niveau = niveau;
        DureeSemaines = dureeSemaines;
    }

    internal static NiveauLangue Creer(Niveau niveau, int dureeSemaines)
    {
        if (!Enum.IsDefined(niveau))
        {
            throw new ArgumentException("Le niveau est inconnu.", nameof(niveau));
        }

        if (dureeSemaines < 1 || dureeSemaines > MaxSemaines)
        {
            throw new ArgumentException(
                $"La durée du niveau {niveau} doit être comprise entre 1 et {MaxSemaines} semaines.", nameof(dureeSemaines));
        }

        return new NiveauLangue(niveau, dureeSemaines);
    }
}
