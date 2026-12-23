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

    private MouvementStock(Guid siteId, TypeMouvementStock type, int quantite, DateTimeOffset le, int stockApres)
    {
        SiteId = siteId;
        Type = type;
        Quantite = quantite;
        Le = le;
        StockApres = stockApres;
    }

    internal static MouvementStock Creer(Guid siteId, TypeMouvementStock type, int quantite, DateTimeOffset le, int stockApres) =>
        new(siteId, type, quantite, le, stockApres);
}
