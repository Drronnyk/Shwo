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
    /// Le tableau de bord d'un site sur un mois, un trimestre ou une année : recettes, modes de paiement,
    /// impayés du jour, inscriptions et langues suivies. Une secrétaire voit toujours son site.
    /// </summary>
    /// <param name="siteId">Le site voulu. Sans site : tous les sites additionnés (directeur).</param>
    /// <param name="periode">Mois (par défaut), Trimestre ou Annee.</param>
    /// <param name="date">Un jour de la période voulue (AAAA-MM-JJ). Sans date : aujourd'hui.</param>
    /// <param name="obtenir">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    /// <response code="200">Les chiffres de la période, les douze derniers mois et, pour le directeur, la comparaison des sites.</response>
    /// <response code="400">Date hors d'une année plausible.</response>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<TableauDeBordDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TableauDeBordDto>> Obtenir(
        [FromQuery] Guid? siteId,
        [FromQuery] PeriodeTableau? periode,
        [FromQuery] DateOnly? date,
        [FromServices] ObtenirTableauDeBord obtenir,
        CancellationToken ct)
    {
        Resultat<TableauDeBordDto> resultat = await obtenir.ExecuterAsync(
            new TableauDeBordRequete(siteId, periode ?? PeriodeTableau.Mois, date), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }
}
