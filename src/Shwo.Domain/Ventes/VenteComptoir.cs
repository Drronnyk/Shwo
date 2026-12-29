using Shwo.Domain.Apprenants;
using Shwo.Domain.Common;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Ventes;

/// <summary>
/// Un document vendu au comptoir, hors de toute inscription : à un apprenant du centre ou à un client de passage.
/// </summary>
/// <remarks>
/// Le détail (document, prix, règlement, numéro de reçu, annulation) est la même <see cref="VenteDocument"/> que dans
/// un dossier d'inscription : mêmes règles, même compteur de reçus. Seul l'acheteur change.
/// </remarks>
public sealed class VenteComptoir : Entite
{
    public Guid SiteId { get; private set; }

    /// <summary>L'acheteur, s'il est apprenant du centre. Null pour un client.</summary>
    public Guid? ApprenantId { get; private set; }

    /// <summary>L'acheteur, s'il n'est pas apprenant. Toujours l'un ou l'autre, jamais les deux.</summary>
    public Guid? ClientId { get; private set; }

    public VenteDocument Vente { get; private set; }

    /// <summary>Constructeur réservé à EF Core.</summary>
    private VenteComptoir() => Vente = null!;

    private VenteComptoir(Guid siteId, Guid? apprenantId, Guid? clientId, VenteDocument vente)
    {
        SiteId = siteId;
        ApprenantId = apprenantId;
        ClientId = clientId;
        Vente = vente;
    }

    public static VenteComptoir AUnApprenant(
        Apprenant apprenant, Guid siteId, Guid documentId, string titre, Montant prixUnitaire, int quantite,
        ModePaiement mode, string? reference, DateOnly dateVente)
    {
        ArgumentNullException.ThrowIfNull(apprenant);
        return new VenteComptoir(
            Garde.IdObligatoire(siteId, "Le site de la vente", nameof(siteId)), apprenant.Id, null,
            VenteDocument.Creer(documentId, titre, prixUnitaire, quantite, mode, reference, dateVente));
    }

    public static VenteComptoir AUnClient(
        Client client, Guid siteId, Guid documentId, string titre, Montant prixUnitaire, int quantite,
        ModePaiement mode, string? reference, DateOnly dateVente)
    {
        ArgumentNullException.ThrowIfNull(client);
        return new VenteComptoir(
            Garde.IdObligatoire(siteId, "Le site de la vente", nameof(siteId)), null, client.Id,
            VenteDocument.Creer(documentId, titre, prixUnitaire, quantite, mode, reference, dateVente));
    }

    /// <summary>La vente reste visible avec son motif. Le cas d'usage remet les exemplaires en stock.</summary>
    public void Annuler(string motif) => Vente.Annuler(motif);
}
