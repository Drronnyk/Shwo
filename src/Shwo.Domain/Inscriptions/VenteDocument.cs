using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Un document (manuel, cahier…) vendu à l'apprenant d'une inscription et payé comptant : il a son propre reçu,
/// et ne s'ajoute pas à ce que l'apprenant doit pour ses cours. Il appartient à l'agrégat Inscription, ou à une
/// <see cref="Ventes.VenteComptoir"/> quand la vente se fait sans inscription.
/// </summary>
/// <remarks>
/// Le titre et le prix sont copiés au moment de la vente : le reçu reste juste si le catalogue change ensuite.
/// Une vente ne se supprime jamais : elle s'annule avec un motif, et les exemplaires reviennent en stock.
/// </remarks>
public sealed class VenteDocument : Entite
{
    /// <summary>Au-delà, ce n'est plus une vente au guichet mais une commande.</summary>
    public const int QuantiteMax = 20;

    public const int LongueurMaxTitre = 150;

    public Guid DocumentId { get; private set; }

    public string Titre { get; private set; }

    public Montant PrixUnitaire { get; private set; }

    public int Quantite { get; private set; }

    /// <summary>Le prix unitaire multiplié par la quantité : ce que l'apprenant a payé.</summary>
    public Montant Montant { get; private set; }

    public ModePaiement Mode { get; private set; }

    /// <summary>Référence de la transaction Mobile Money ou du virement. Absente pour les espèces.</summary>
    public string? Reference { get; private set; }

    public DateOnly DateVente { get; private set; }

    /// <summary>Le paiement de cours réglé en même temps : les deux tiennent alors sur une seule facture. Null pour une vente seule.</summary>
    public Guid? PaiementId { get; private set; }

    public bool EstAnnulee { get; private set; }

    public string? MotifAnnulation { get; private set; }

    /// <summary>
    /// Numéro du reçu, attribué par la base à l'enregistrement, avec le même compteur que les paiements :
    /// un numéro n'est jamais donné deux fois dans le centre. Vaut 0 tant que la vente n'est pas enregistrée.
    /// </summary>
    public long NumeroRecu { get; private set; }

    /// <summary>Qui a encaissé la vente, comme pour un <see cref="Paiement"/>.</summary>
    public string? EncaissePar { get; private set; }

    /// <summary>Constructeur réservé à EF Core.</summary>
    private VenteDocument()
    {
        Titre = null!;
        PrixUnitaire = null!;
        Montant = null!;
    }

    private VenteDocument(Guid documentId, string titre, Montant prixUnitaire, int quantite, ModePaiement mode, string? reference, DateOnly dateVente)
    {
        DocumentId = documentId;
        Titre = titre;
        PrixUnitaire = prixUnitaire;
        Quantite = quantite;
        Montant = Montant.Creer(prixUnitaire.Valeur * quantite);
        Mode = mode;
        Reference = reference;
        DateVente = dateVente;
    }

    internal static VenteDocument Creer(
        Guid documentId, string titre, Montant prixUnitaire, int quantite, ModePaiement mode, string? reference, DateOnly dateVente)
    {
        Garde.IdObligatoire(documentId, "Le document vendu", nameof(documentId));
        string titreValide = Garde.TexteObligatoire(titre, "Le titre du document", LongueurMaxTitre, nameof(titre));
        ArgumentNullException.ThrowIfNull(prixUnitaire);

        if (prixUnitaire == Montant.Zero)
        {
            throw new ArgumentException("Le prix d'un document vendu doit être strictement positif.", nameof(prixUnitaire));
        }

        if (quantite < 1 || quantite > QuantiteMax)
        {
            throw new ArgumentException($"La quantité vendue doit être comprise entre 1 et {QuantiteMax} exemplaires.", nameof(quantite));
        }

        if (dateVente == default)
        {
            throw new ArgumentException("La date de la vente est obligatoire.", nameof(dateVente));
        }

        string? referenceValide = ReferencePaiement.Verifier(mode, reference);
        return new VenteDocument(documentId, titreValide, prixUnitaire, quantite, mode, referenceValide, dateVente);
    }

    /// <summary>Une facture n'a qu'un mode de paiement et qu'une date : sans cela, la vente garde son propre reçu.</summary>
    internal void RattacherSiReglesEnsemble(Paiement paiement)
    {
        if (!paiement.EstAnnule && paiement.Mode == Mode && paiement.Reference == Reference && paiement.DatePaiement == DateVente)
        {
            PaiementId = paiement.Id;
        }
    }

    internal void Annuler(string motif)
    {
        if (EstAnnulee)
        {
            throw new InvalidOperationException("Cette vente est déjà annulée.");
        }

        MotifAnnulation = Garde.TexteObligatoire(motif, "Le motif d'annulation", Paiement.LongueurMaxMotif, nameof(motif));
        EstAnnulee = true;
    }
}
