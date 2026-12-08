using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Referentiel;

namespace Shwo.Api.Controllers;

[ApiController]
[Route("api/langues")]
[Produces("application/json")]
public sealed class LanguesController : ControllerBase
{
    /// <summary>Ajoute une langue enseignée (US-02).</summary>
    /// <response code="201">La langue est créée.</response>
    /// <response code="400">Le nom ou le code est invalide.</response>
    /// <response code="409">Une langue porte déjà ce code.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Creer(
        CreerLangueCommande commande,
        [FromServices] CreerLangue creerLangue,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await creerLangue.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? Created($"/api/langues/{resultat.Valeur}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Liste les langues enseignées.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<IReadOnlyList<LangueDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<LangueDto>> Lister([FromServices] ListerLangues listerLangues, CancellationToken ct) =>
        await listerLangues.ExecuterAsync(ct);
}
