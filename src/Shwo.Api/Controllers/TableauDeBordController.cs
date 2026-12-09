using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.TableauDeBord;

namespace Shwo.Api.Controllers;

[ApiController]
[Route("api/tableau-de-bord")]
[Produces("application/json")]
public sealed class TableauDeBordController : ControllerBase
{
    /// <summary>
    /// Les recettes d'un mois et les impayés du jour, site par site (US-11, directeur seulement).
    /// </summary>
    /// <param name="annee">L'année du mois voulu. Sans année ni mois : le mois en cours.</param>
    /// <param name="mois">Le mois voulu, de 1 à 12.</param>
    /// <param name="obtenir">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    /// <response code="200">Un bilan par site, trié par nom, et les totaux.</response>
    /// <response code="400">Mois hors de 1 à 12, ou année sans mois.</response>
    [HttpGet]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<TableauDeBordDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TableauDeBordDto>> Obtenir(
        [FromQuery] int? annee,
        [FromQuery] int? mois,
        [FromServices] ObtenirTableauDeBord obtenir,
        CancellationToken ct)
    {
        Resultat<TableauDeBordDto> resultat = await obtenir.ExecuterAsync(new TableauDeBordRequete(annee, mois), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }
}
