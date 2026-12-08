using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Sites;

namespace Shwo.Api.Controllers;

[ApiController]
[Route("api/sites")]
[Produces("application/json")]
[Authorize(Policy = Politiques.Direction)]
public sealed class SitesController : ControllerBase
{
    /// <summary>Crée un site du centre (US-01).</summary>
    /// <response code="201">Le site est créé. L'en-tête Location contient son adresse.</response>
    /// <response code="409">Un site porte déjà ce nom.</response>
    [HttpPost]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Creer(
        CreerSiteCommande commande,
        [FromServices] CreerSite creerSite,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await creerSite.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? Created($"/api/sites/{resultat.Valeur}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }
}
