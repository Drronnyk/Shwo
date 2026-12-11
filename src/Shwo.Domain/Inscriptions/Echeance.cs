using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Une somme due à une date : les frais d'inscription ou le prix du niveau
/// (les mensualités de l'ancien modèle restent lisibles).
/// Elle appartient à l'agrégat Inscription et n'est créée que par lui.
/// </summary>
public sealed class Echeance : Entite
{
    public TypeEcheance Type { get; private set; }

    /// <summary>Numéro d'une mensualité de l'ancien modèle (1, 2, 3…). Vaut 0 sinon.</summary>
    public int Numero { get; private set; }

    public DateOnly DateEcheance { get; private set; }

    public Montant MontantDu { get; private set; }

    private Echeance(TypeEcheance type, int numero, DateOnly dateEcheance, Montant montantDu)
    {
        Type = type;
        Numero = numero;
        DateEcheance = dateEcheance;
        MontantDu = montantDu;
    }

    internal static Echeance FraisInscription(DateOnly date, Montant montant) =>
        new(TypeEcheance.FraisInscription, 0, date, montant);

    internal static Echeance PrixNiveau(DateOnly date, Montant montant) =>
        new(TypeEcheance.PrixNiveau, 0, date, montant);
}
