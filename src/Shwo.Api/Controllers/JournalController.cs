using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Journal;
using Shwo.Domain.Journal;

namespace Shwo.Api.Controllers;

/// <summary>Le journal d'activité du centre, en lecture seule et pour le directeur : aucune route ne le modifie.</summary>
[ApiController]
[Route("api/journal")]
[Produces("application/json")]
public sealed class JournalController : ControllerBase
{
    /// <summary>50 actions par page, de la plus récente à la plus ancienne.</summary>
    /// <param name="categorie">Argent, Reglages ou Acces. Sans catégorie : tout.</param>
    /// <param name="lister">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    /// <param name="page">À partir de 1.</param>
    [HttpGet]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<PageJournalDto>(StatusCodes.Status200OK)]
    public async Task<PageJournalDto> Lister(
        [FromQuery] CategorieJournal? categorie, [FromServices] ListerJournal lister, CancellationToken ct, [FromQuery] int page = 1) =>
        await lister.ExecuterAsync(categorie, page, ct);
}
