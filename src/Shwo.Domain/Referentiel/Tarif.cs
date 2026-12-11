using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Le prix d'une langue à un niveau, dans un site : ce que coûte le niveau entier (ex. 120 000 FCFA l'allemand B1).
/// Un même cours peut coûter plus cher à Bonapriso qu'à Bastos. Les frais d'inscription, eux, sont ceux de la langue.
/// </summary>
public sealed class Tarif : Entite
{
    public Guid LangueId { get; private set; }

    public Guid SiteId { get; private set; }

    public Niveau Niveau { get; private set; }

    /// <summary>Le prix du niveau entier, payé librement jusqu'à la fin du niveau.</summary>
    public Montant Prix { get; private set; }

    private Tarif(Guid langueId, Guid siteId, Niveau niveau, Montant prix)
    {
        LangueId = langueId;
        SiteId = siteId;
        Niveau = niveau;
        Prix = prix;
    }

    public static Tarif Creer(Guid langueId, Guid siteId, Niveau niveau, Montant prix)
    {
        Garde.IdObligatoire(langueId, "La langue du tarif", nameof(langueId));
        Garde.IdObligatoire(siteId, "Le site du tarif", nameof(siteId));

        if (!Enum.IsDefined(niveau))
        {
            throw new ArgumentException("Le niveau du tarif est inconnu.", nameof(niveau));
        }

        VerifierPrix(prix);

        return new Tarif(langueId, siteId, niveau, prix);
    }

    /// <summary>
    /// Change le prix pour les futures inscriptions. Les inscriptions existantes
    /// gardent le prix copié au moment de leur création.
    /// </summary>
    public void ModifierPrix(Montant prix)
    {
        VerifierPrix(prix);
        Prix = prix;
    }

    private static void VerifierPrix(Montant prix)
    {
        ArgumentNullException.ThrowIfNull(prix);

        if (prix == Montant.Zero)
        {
            throw new ArgumentException("Le prix du niveau doit être strictement positif.", nameof(prix));
        }
    }
}
