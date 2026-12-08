using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Referentiel;

namespace Shwo.Api.Controllers;

[ApiController]
[Route("api/tarifs")]
[Produces("application/json")]
public sealed class TarifsController : ControllerBase
{
    /// <summary>Fixe la mensualité et les frais d'inscription d'une langue à un niveau (US-03).</summary>
    /// <response code="201">Le tarif est créé.</response>
    /// <response code="400">Un montant est invalide (négatif, avec des centimes, mensualité nulle).</response>
    /// <response code="404">La langue n'existe pas.</response>
    /// <response code="409">Un tarif existe déjà pour cette langue à ce niveau.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Creer(
        CreerTarifCommande commande,
        [FromServices] CreerTarif creerTarif,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await creerTarif.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? Created($"/api/tarifs/{resultat.Valeur}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Liste les tarifs en vigueur.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<IReadOnlyList<TarifDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<TarifDto>> Lister([FromServices] ListerTarifs listerTarifs, CancellationToken ct) =>
        await listerTarifs.ExecuterAsync(ct);
}
