using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Impayes;

namespace Shwo.Api.Controllers;

[ApiController]
[Route("api/impayes")]
[Produces("application/json")]
public sealed class ImpayesController : ControllerBase
{
    /// <summary>
    /// Les dossiers en retard de paiement (frais après 7 jours, solde du niveau après la fin du niveau), du plus ancien retard au plus récent.
    /// </summary>
    /// <param name="siteId">Le site voulu. Sans site, le directeur voit tous les sites.
    /// Une secrétaire voit toujours le sien, quel que soit le site demandé.</param>
    /// <param name="lister">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<ListeImpayesDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ListeImpayesDto>> Lister(
        [FromQuery] Guid? siteId,
        [FromServices] ListerImpayes lister,
        CancellationToken ct) =>
        Ok(await lister.ExecuterAsync(new ListerImpayesRequete(siteId), ct));
}
