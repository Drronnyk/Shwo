using Shwo.Domain.Common;

namespace Shwo.Domain.Documents;

/// <summary>
/// Une ligne de l'historique du stock : qui ne se modifie ni ne se supprime, pour pouvoir toujours
/// expliquer d'où vient une quantité.
/// </summary>
public sealed class MouvementStock : Entite
{
    public Guid SiteId { get; private set; }

    public TypeMouvementStock Type { get; private set; }

    /// <summary>Le nombre d'exemplaires concernés, toujours positif : le type dit s'ils entrent ou sortent.</summary>
    public int Quantite { get; private set; }

    public DateTimeOffset Le { get; private set; }

    /// <summary>Le stock du site juste après ce mouvement.</summary>
    public int StockApres { get; private set; }

    /// <summary>Pour une vente ou son annulation : la vente concernée (et son reçu). Null pour une entrée en stock.</summary>
    public Guid? VenteId { get; private set; }

    /// <summary>Pour une remise ou son annulation : le livre compris de l'inscription. Null sinon.</summary>
    public Guid? LivreComprisId { get; private set; }

    private MouvementStock(
        Guid siteId, TypeMouvementStock type, int quantite, DateTimeOffset le, int stockApres, Guid? venteId, Guid? livreComprisId)
    {
        VenteId = venteId;
        LivreComprisId = livreComprisId;
        SiteId = siteId;
        Type = type;
        Quantite = quantite;
        Le = le;
        StockApres = stockApres;
    }

    internal static MouvementStock Creer(
        Guid siteId, TypeMouvementStock type, int quantite, DateTimeOffset le, int stockApres,
        Guid? venteId = null, Guid? livreComprisId = null) =>
        new(siteId, type, quantite, le, stockApres, venteId, livreComprisId);
}
