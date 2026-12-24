using Shwo.Application.Documents;
using Shwo.Domain.Documents;

namespace Shwo.Application.Abstractions;

public interface IDocumentDepot
{
    /// <summary>Le document avec ses stocks, suivi : le cas d'usage le modifie. L'historique n'est pas chargé.</summary>
    Task<Document?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Tout le catalogue avec les stocks, en lecture seule.</summary>
    Task<IReadOnlyList<Document>> ListerAsync(CancellationToken ct);

    /// <summary>Un autre document porte déjà ce titre (sans tenir compte des majuscules ni des espaces autour).</summary>
    Task<bool> TitreExisteAsync(string titre, Guid? sauf, CancellationToken ct);

    /// <summary>Les derniers mouvements d'un document, du plus récent au plus ancien, d'un site ou de tous.</summary>
    Task<IReadOnlyList<MouvementStock>> ListerMouvementsAsync(Guid documentId, Guid? siteId, int limite, CancellationToken ct);

    /// <summary>
    /// Pour chaque site où il s'est passé quelque chose (ou un seul) : les exemplaires vendus et remis, retours déduits,
    /// et ceux encore dus aux inscriptions en cours.
    /// </summary>
    Task<IReadOnlyList<SortiesSiteDto>> CompterSortiesAsync(Guid documentId, Guid? siteId, CancellationToken ct);

    void Ajouter(Document document);
}
