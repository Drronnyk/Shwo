using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Sites;
using Shwo.Domain.Documents;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Documents;

public sealed record MettreDocumentEnStockCommande(Guid DocumentId, Guid SiteId, int Quantite);

/// <summary>
/// Des exemplaires arrivent dans un site : la secrétaire les met en stock dans le sien, le directeur dans n'importe lequel.
/// </summary>
public sealed class MettreDocumentEnStock(
    IDocumentDepot documents,
    ISiteDepot sites,
    IUniteDeTravail uniteDeTravail,
    IPerimetreUtilisateur perimetre,
    TimeProvider horloge)
{
    public async Task<Resultat<DocumentDto>> ExecuterAsync(MettreDocumentEnStockCommande commande, CancellationToken ct = default)
    {
        Document? document = await documents.TrouverAsync(commande.DocumentId, ct);
        if (document is null)
        {
            return Erreur.Introuvable("Le document");
        }

        Site? site = perimetre.Autorise(commande.SiteId) ? await sites.TrouverAsync(commande.SiteId, ct) : null;
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        if (SiteFerme.Refus(site, "entrées en stock") is Erreur ferme)
        {
            return ferme;
        }

        if (!document.Actif)
        {
            return Erreur.Conflit($"« {document.Titre} » est retiré du catalogue : remettez-le en vente avant de le mettre en stock.");
        }

        document.MettreEnStock(site.Id, commande.Quantite, horloge.GetUtcNow());
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<DocumentDto>.Succes(DocumentDto.Depuis(document, perimetre.SiteImpose));
    }
}

/// <summary>
/// L'historique du stock d'un document : les 100 derniers mouvements, d'un site ou de tous.
/// La secrétaire ne lit que celui de son site.
/// </summary>
public sealed class ListerMouvementsStock(IDocumentDepot documents, IPerimetreUtilisateur perimetre)
{
    public const int Limite = 100;

    public async Task<Resultat<IReadOnlyList<MouvementStockDto>>> ExecuterAsync(Guid documentId, Guid? siteId, CancellationToken ct = default)
    {
        if (siteId is Guid demande && !perimetre.Autorise(demande))
        {
            return Erreur.Introuvable("Le site");
        }

        if (await documents.TrouverAsync(documentId, ct) is null)
        {
            return Erreur.Introuvable("Le document");
        }

        IReadOnlyList<MouvementStock> mouvements = await documents.ListerMouvementsAsync(
            documentId, siteId ?? perimetre.SiteImpose, Limite, ct);
        return Resultat<IReadOnlyList<MouvementStockDto>>.Succes(mouvements.Select(MouvementStockDto.Depuis).ToList());
    }
}

/// <summary>Les exemplaires vendus, remis et encore à remettre, site par site. La secrétaire ne voit que le sien.</summary>
public sealed class CompterSortiesDocument(IDocumentDepot documents, IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<IReadOnlyList<SortiesSiteDto>>> ExecuterAsync(Guid documentId, CancellationToken ct = default) =>
        await documents.TrouverAsync(documentId, ct) is null
            ? Erreur.Introuvable("Le document")
            : Resultat<IReadOnlyList<SortiesSiteDto>>.Succes(
                await documents.CompterSortiesAsync(documentId, perimetre.SiteImpose, ct));
}

/// <summary>Peut-on vendre ces exemplaires dans ce site ? La même réponse dans un dossier et au comptoir.</summary>
internal static class StockVendable
{
    public static Erreur? Refus(Document document, Site site, int quantite)
    {
        if (!document.Actif)
        {
            return Erreur.Conflit($"« {document.Titre} » est retiré du catalogue : il ne se vend plus.");
        }

        // Le message nomme le site : la secrétaire sait tout de suite où il en reste (ou pas).
        int disponible = document.QuantiteEnStock(site.Id);
        return disponible >= quantite
            ? null
            : Erreur.Conflit(disponible == 0
                ? $"Il n'y a plus aucun exemplaire de « {document.Titre} » à {site.Nom}."
                : $"Il ne reste que {disponible} exemplaire{(disponible > 1 ? "s" : string.Empty)} de « {document.Titre} » à {site.Nom}.");
    }
}
