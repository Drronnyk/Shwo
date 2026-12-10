using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Les réglages du centre entier. Il n'en existe qu'un exemplaire.
/// Pour l'instant : les frais d'inscription, les mêmes pour toutes les langues et tous les sites,
/// payés une seule fois au début de chaque inscription.
/// </summary>
public sealed class ParametresCentre : Entite
{
    public Montant FraisInscription { get; private set; }

    private ParametresCentre(Montant fraisInscription)
    {
        FraisInscription = fraisInscription;
    }

    public static ParametresCentre Creer() => new(Montant.Zero);

    /// <summary>Les inscriptions déjà faites gardent les frais copiés à leur création.</summary>
    public void ModifierFraisInscription(Montant fraisInscription)
    {
        ArgumentNullException.ThrowIfNull(fraisInscription);
        FraisInscription = fraisInscription;
    }
}
