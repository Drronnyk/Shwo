using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Le prix d'une langue à un niveau, dans un site : la mensualité. Un même cours peut coûter
/// plus cher à Bonapriso qu'à Bastos. Les frais d'inscription, eux, sont ceux du centre (ParametresCentre).
/// </summary>
public sealed class Tarif : Entite
{
    public Guid LangueId { get; private set; }

    public Guid SiteId { get; private set; }

    public Niveau Niveau { get; private set; }

    public Montant Mensualite { get; private set; }

    private Tarif(Guid langueId, Guid siteId, Niveau niveau, Montant mensualite)
    {
        LangueId = langueId;
        SiteId = siteId;
        Niveau = niveau;
        Mensualite = mensualite;
    }

    public static Tarif Creer(Guid langueId, Guid siteId, Niveau niveau, Montant mensualite)
    {
        Garde.IdObligatoire(langueId, "La langue du tarif", nameof(langueId));
        Garde.IdObligatoire(siteId, "Le site du tarif", nameof(siteId));

        if (!Enum.IsDefined(niveau))
        {
            throw new ArgumentException("Le niveau du tarif est inconnu.", nameof(niveau));
        }

        VerifierMensualite(mensualite);

        return new Tarif(langueId, siteId, niveau, mensualite);
    }

    /// <summary>
    /// Change le prix pour les futures inscriptions. Les inscriptions existantes
    /// gardent la mensualité copiée au moment de leur création.
    /// </summary>
    public void ModifierMensualite(Montant mensualite)
    {
        VerifierMensualite(mensualite);
        Mensualite = mensualite;
    }

    private static void VerifierMensualite(Montant mensualite)
    {
        ArgumentNullException.ThrowIfNull(mensualite);

        if (mensualite == Montant.Zero)
        {
            throw new ArgumentException("La mensualité doit être strictement positive.", nameof(mensualite));
        }
    }
}
