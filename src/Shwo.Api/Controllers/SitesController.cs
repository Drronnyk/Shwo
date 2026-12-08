using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Sites;

namespace Shwo.Api.Controllers;

[ApiController]
[Route("api/sites")]
[Produces("application/json")]
public sealed class SitesController : ControllerBase
{
    /// <summary>Liste les sites, par ordre alphabétique. Une secrétaire ou un enseignant ne voit que le sien.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    public async Task<IReadOnlyList<SiteDto>> Lister([FromServices] ListerSites listerSites, CancellationToken ct) =>
        await listerSites.ExecuterAsync(ct);

    /// <summary>Crée un site du centre (US-01).</summary>
    /// <response code="201">Le site est créé. L'en-tête Location contient son adresse.</response>
    /// <response code="409">Un site porte déjà ce nom.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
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
