using Shwo.Domain.Common;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Plateforme;

public enum StatutFacture
{
    APayer = 1,
    Reglee = 2,

    /// <summary>L'abonnement a changé avant le paiement : une autre facture la remplace. Son numéro reste pris.</summary>
    Annulee = 3,
}

/// <summary>
/// Un mois d'abonnement à Shwo, facturé à un centre pour tous ses sites. Elle est émise avant l'échéance,
/// et son paiement ouvre le mois suivant.
/// </summary>
/// <remarks>Le nom du forfait, le prix et la TVA sont recopiés : changer un tarif ne réécrit pas une facture déjà émise.</remarks>
public sealed class Facture : Entite
{
    public const int LongueurMaxReference = 100;

    /// <summary>Commun à toute la plateforme, sans trou : c'est Shwo qui facture.</summary>
    public long Numero { get; private set; }

    public Guid CentreId { get; private set; }

    public string Forfait { get; private set; }

    /// <summary>Le prix du mois, taxes comprises.</summary>
    public Montant Montant { get; private set; }

    /// <summary>En pour cent. Null : pas de TVA sur la facture.</summary>
    public decimal? TauxTva { get; private set; }

    public DateOnly EmiseLe { get; private set; }

    /// <summary>Le jour où le centre est bloqué si elle n'est pas réglée.</summary>
    public DateOnly Echeance { get; private set; }

    public StatutFacture Statut { get; private set; } = StatutFacture.APayer;

    public DateOnly? RegleeLe { get; private set; }

    public ModePaiement? Mode { get; private set; }

    public string? Reference { get; private set; }

    public string NumeroLisible => $"FAC-{Numero:D6}";

    /// <summary>Le montant sans la TVA, arrondi au franc.</summary>
    public Montant HorsTaxe => TauxTva is decimal taux
        ? Montant.Creer(Math.Round(Montant.Valeur / (1 + (taux / 100)), 0, MidpointRounding.AwayFromZero))
        : Montant;

    public Montant Tva => Montant - HorsTaxe;

    private Facture(
        long numero, Guid centreId, string forfait, Montant montant, decimal? tauxTva, DateOnly emiseLe, DateOnly echeance)
    {
        Numero = numero;
        CentreId = centreId;
        Forfait = forfait;
        Montant = montant;
        TauxTva = tauxTva;
        EmiseLe = emiseLe;
        Echeance = echeance;
    }

    public static Facture Emettre(
        long numero, Guid centreId, string forfait, Montant montant, decimal? tauxTva, DateOnly emiseLe, DateOnly echeance)
    {
        ArgumentNullException.ThrowIfNull(montant);
        if (montant.Valeur == 0)
        {
            throw new ArgumentException("Une facture ne peut pas être de zéro franc.", nameof(montant));
        }

        EmetteurFactures.ValiderTaux(tauxTva);
        return new Facture(numero, centreId, forfait, montant, tauxTva, emiseLe, echeance);
    }

    public void Regler(ModePaiement mode, string? reference, DateOnly le)
    {
        ExigerAPayer();
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentException("Le mode de paiement est inconnu.", nameof(mode));
        }

        Reference = string.IsNullOrWhiteSpace(reference)
            ? null
            : Garde.TexteObligatoire(reference, "La référence", LongueurMaxReference, nameof(reference));
        Mode = mode;
        RegleeLe = le;
        Statut = StatutFacture.Reglee;
    }

    public void Annuler()
    {
        ExigerAPayer();
        Statut = StatutFacture.Annulee;
    }

    private void ExigerAPayer()
    {
        if (Statut != StatutFacture.APayer)
        {
            throw new InvalidOperationException(
                Statut == StatutFacture.Reglee ? "Cette facture est déjà réglée." : "Cette facture est annulée.");
        }
    }
}
