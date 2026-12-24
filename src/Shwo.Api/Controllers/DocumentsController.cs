using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Documents;
using Shwo.Domain.Referentiel;

namespace Shwo.Api.Controllers;

/// <summary>La fiche d'un document. La langue et le niveau sont facultatifs ; un niveau exige une langue.</summary>
public sealed record DocumentRequete(string Titre, Guid? LangueId, Niveau? Niveau, decimal Prix);

/// <summary>Des exemplaires reçus dans un site.</summary>
public sealed record MiseEnStockRequete(Guid SiteId, int Quantite);

/// <summary>
/// L'onglet Documents : le catalogue des documents vendus par le centre (manuels, cahiers…) et leur stock site par site.
/// Le directeur tient le catalogue ; la secrétaire consulte et met en stock dans son site.
/// </summary>
[ApiController]
[Route("api/documents")]
[Produces("application/json")]
public sealed class DocumentsController : ControllerBase
{
    /// <summary>Le catalogue, documents en vente d'abord. La secrétaire ne voit que le stock de son site.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    public async Task<IReadOnlyList<DocumentDto>> Lister([FromServices] ListerDocuments lister, CancellationToken ct) =>
        await lister.ExecuterAsync(ct);

    /// <summary>Ajoute un document au catalogue, sans stock.</summary>
    /// <response code="201">Le document créé.</response>
    /// <response code="400">Titre vide ou trop long, prix nul, niveau sans langue.</response>
    /// <response code="404">La langue n'existe pas.</response>
    /// <response code="409">Un document porte déjà ce titre.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DocumentDto>> Creer(DocumentRequete requete, [FromServices] CreerDocument creer, CancellationToken ct)
    {
        Resultat<DocumentDto> resultat = await creer.ExecuterAsync(
            new CreerDocumentCommande(requete.Titre, requete.LangueId, requete.Niveau, requete.Prix), ct);

        return resultat.EstSucces
            ? Created($"/api/documents/{resultat.Valeur!.Id}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Corrige un document. Le nouveau prix vaut pour les ventes à venir.</summary>
    /// <response code="404">Le document ou la langue n'existe pas.</response>
    /// <response code="409">Un autre document porte déjà ce titre.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DocumentDto>> Modifier(
        Guid id, DocumentRequete requete, [FromServices] ModifierDocument modifier, CancellationToken ct) =>
        Repondre(await modifier.ExecuterAsync(
            new ModifierDocumentCommande(id, requete.Titre, requete.LangueId, requete.Niveau, requete.Prix), ct));

    /// <summary>Retire un document du catalogue : il ne se met plus en stock et ne se vend plus. Rien n'est effacé.</summary>
    /// <response code="409">Il est déjà retiré.</response>
    [HttpPost("{id:guid}/retrait")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DocumentDto>> Retirer(Guid id, [FromServices] ChangerCatalogueDocument changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, actif: false, ct));

    /// <summary>Remet en vente un document retiré du catalogue.</summary>
    /// <response code="409">Il est déjà en vente.</response>
    [HttpPost("{id:guid}/remise-en-vente")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DocumentDto>> Remettre(Guid id, [FromServices] ChangerCatalogueDocument changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, actif: true, ct));

    /// <summary>Met en stock des exemplaires reçus dans un site. La secrétaire, seulement dans le sien.</summary>
    /// <response code="400">Quantité hors limites (1 à 10 000).</response>
    /// <response code="404">Le document n'existe pas, ou le site n'existe pas (ou n'est pas le vôtre).</response>
    /// <response code="409">Site fermé, document retiré du catalogue, ou stock modifié au même moment par un autre guichet.</response>
    [HttpPost("{id:guid}/stock")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<DocumentDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DocumentDto>> MettreEnStock(
        Guid id, MiseEnStockRequete requete, [FromServices] MettreDocumentEnStock mettreEnStock, CancellationToken ct) =>
        Repondre(await mettreEnStock.ExecuterAsync(new MettreDocumentEnStockCommande(id, requete.SiteId, requete.Quantite), ct));

    /// <summary>Les 100 derniers mouvements du stock, du plus récent au plus ancien, d'un site ou de tous.</summary>
    /// <response code="404">Le document n'existe pas, ou le site n'est pas le vôtre.</response>
    [HttpGet("{id:guid}/mouvements")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<IReadOnlyList<MouvementStockDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<MouvementStockDto>>> Mouvements(
        Guid id, [FromQuery] Guid? siteId, [FromServices] ListerMouvementsStock lister, CancellationToken ct)
    {
        Resultat<IReadOnlyList<MouvementStockDto>> resultat = await lister.ExecuterAsync(id, siteId, ct);
        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Les exemplaires vendus, remis avec les frais et encore à remettre, site par site.</summary>
    /// <response code="404">Le document n'existe pas.</response>
    [HttpGet("{id:guid}/sorties")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<IReadOnlyList<SortiesSiteDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<SortiesSiteDto>>> Sorties(
        Guid id, [FromServices] CompterSortiesDocument compter, CancellationToken ct)
    {
        Resultat<IReadOnlyList<SortiesSiteDto>> resultat = await compter.ExecuterAsync(id, ct);
        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    private ActionResult<DocumentDto> Repondre(Resultat<DocumentDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
