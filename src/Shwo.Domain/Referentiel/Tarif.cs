using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Le prix d'une langue à un niveau donné : une mensualité et des frais d'inscription uniques.
/// </summary>
public sealed class Tarif : Entite
{
    public Guid LangueId { get; private set; }

    public Niveau Niveau { get; private set; }

    public Montant Mensualite { get; private set; }

    public Montant FraisInscription { get; private set; }

    private Tarif(Guid langueId, Niveau niveau, Montant mensualite, Montant fraisInscription)
    {
        LangueId = langueId;
        Niveau = niveau;
        Mensualite = mensualite;
        FraisInscription = fraisInscription;
    }

    public static Tarif Creer(Guid langueId, Niveau niveau, Montant mensualite, Montant fraisInscription)
    {
        Garde.IdObligatoire(langueId, "La langue du tarif", nameof(langueId));

        if (!Enum.IsDefined(niveau))
        {
            throw new ArgumentException("Le niveau du tarif est inconnu.", nameof(niveau));
        }

        VerifierMontants(mensualite, fraisInscription);

        return new Tarif(langueId, niveau, mensualite, fraisInscription);
    }

    /// <summary>
    /// Change les montants pour les futures inscriptions. Les inscriptions existantes
    /// gardent le tarif copié au moment de leur création.
    /// </summary>
    public void ModifierMontants(Montant mensualite, Montant fraisInscription)
    {
        VerifierMontants(mensualite, fraisInscription);

        Mensualite = mensualite;
        FraisInscription = fraisInscription;
    }

    private static void VerifierMontants(Montant mensualite, Montant fraisInscription)
    {
        ArgumentNullException.ThrowIfNull(mensualite);
        ArgumentNullException.ThrowIfNull(fraisInscription);

        if (mensualite == Montant.Zero)
        {
            throw new ArgumentException("La mensualité doit être strictement positive.", nameof(mensualite));
        }
    }
}
