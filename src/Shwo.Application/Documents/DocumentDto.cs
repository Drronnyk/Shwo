using Shwo.Domain.Documents;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Documents;

/// <summary>Le nombre d'exemplaires d'un document dans un site.</summary>
public sealed record StockSiteDto(Guid SiteId, int Quantite);

/// <summary>Une ligne du catalogue, avec les stocks que la personne connectée a le droit de voir.</summary>
public sealed record DocumentDto(
    Guid Id,
    string Titre,
    Guid? LangueId,
    Niveau? Niveau,
    decimal Prix,
    bool Actif,
    IReadOnlyList<StockSiteDto> Stocks,
    DateTimeOffset? PhotoModifieeLe)
{
    /// <param name="siteVisible">Null : tous les sites (le directeur). Sinon, le seul site dont on montre le stock.</param>
    public static DocumentDto Depuis(Document document, Guid? siteVisible = null) => new(
        document.Id,
        document.Titre,
        document.LangueId,
        document.Niveau,
        document.Prix.Valeur,
        document.Actif,
        document.Stocks
            .Where(s => siteVisible is null || s.SiteId == siteVisible)
            .Select(s => new StockSiteDto(s.SiteId, s.Quantite))
            .ToList(),
        document.PhotoModifieeLe);
}

/// <summary>Où sont passés les exemplaires d'un site : vendus, ou remis parce que compris dans les frais.</summary>
/// <param name="ARemettre">Les livres promis à des inscrits qui ne les ont pas encore reçus.</param>
public sealed record SortiesSiteDto(Guid SiteId, int Vendus, int Remis, int ARemettre);

/// <summary>Une ligne de l'historique du stock.</summary>
/// <param name="VenteId">Pour une vente ou son annulation : la vente concernée. Null pour une entrée en stock.</param>
public sealed record MouvementStockDto(Guid Id, Guid SiteId, TypeMouvementStock Type, int Quantite, DateTimeOffset Le, int StockApres, Guid? VenteId = null)
{
    public static MouvementStockDto Depuis(MouvementStock m) => new(m.Id, m.SiteId, m.Type, m.Quantite, m.Le, m.StockApres, m.VenteId);
}
