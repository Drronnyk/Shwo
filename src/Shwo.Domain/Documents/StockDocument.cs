using Shwo.Domain.Common;

namespace Shwo.Domain.Documents;

/// <summary>
/// Les exemplaires d'un document rangés dans un site. Il appartient à l'agrégat Document et n'est modifié que par lui.
/// </summary>
public sealed class StockDocument : Entite
{
    public Guid SiteId { get; private set; }

    public int Quantite { get; private set; }

    private StockDocument(Guid siteId)
    {
        SiteId = siteId;
    }

    internal static StockDocument Ouvrir(Guid siteId) => new(siteId);

    internal void Ajouter(int quantite) => Quantite += quantite;

    internal void Retirer(int quantite) => Quantite -= quantite;
}
