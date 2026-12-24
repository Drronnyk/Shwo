using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;

namespace Shwo.Api.Controllers;

/// <summary>Les forfaits de Shwo, pour la section Tarifs de la page d'accueil publique.</summary>
[ApiController]
[Route("api/forfaits")]
[Produces("application/json")]
public sealed class ForfaitsController : ControllerBase
{
    /// <summary>Les forfaits publiés, dans l'ordre de la page. Un prix null se lit « sur demande », une limite null « illimité ».</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<ForfaitDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ForfaitDto>> Lister([FromServices] ListerForfaits lister, CancellationToken ct) =>
        await lister.PubliesAsync(ct);
}

/// <summary>Le réglage des forfaits, réservé à l'administrateur de la plateforme. Chaque écriture renvoie la liste à jour.</summary>
[ApiController]
[Route("api/plateforme/forfaits")]
[Produces("application/json")]
[Authorize(Policy = Politiques.Plateforme)]
public sealed class PlateformeForfaitsController : ControllerBase
{
    /// <summary>Tous les forfaits, masqués compris.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ForfaitDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ForfaitDto>> Lister([FromServices] ListerForfaits lister, CancellationToken ct) =>
        await lister.TousAsync(ct);

    /// <summary>Ajoute un forfait à la fin de la liste.</summary>
    /// <response code="400">Nom, prix ou limite refusé.</response>
    /// <response code="409">Un autre forfait porte déjà ce nom.</response>
    [HttpPost]
    [ProducesResponseType<IReadOnlyList<ForfaitDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<ForfaitDto>>> Creer(
        SaisieForfait saisie, [FromServices] CreerForfait creer, CancellationToken ct) =>
        Repondre(await creer.ExecuterAsync(saisie, ct));

    /// <summary>Remplace tous les réglages d'un forfait.</summary>
    /// <response code="400">Nom, prix ou limite refusé.</response>
    /// <response code="404">Le forfait n'existe pas.</response>
    /// <response code="409">Un autre forfait porte déjà ce nom.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<IReadOnlyList<ForfaitDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<ForfaitDto>>> Modifier(
        Guid id, SaisieForfait saisie, [FromServices] ModifierForfait modifier, CancellationToken ct) =>
        Repondre(await modifier.ExecuterAsync(id, saisie, ct));

    /// <summary>Range les forfaits dans l'ordre donné.</summary>
    /// <response code="409">Les identifiants ne correspondent plus à la liste.</response>
    [HttpPut("ordre")]
    [ProducesResponseType<IReadOnlyList<ForfaitDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<ForfaitDto>>> Ordonner(
        OrdonnerForfaitsCommande commande, [FromServices] OrdonnerForfaits ordonner, CancellationToken ct) =>
        Repondre(await ordonner.ExecuterAsync(commande, ct));

    /// <response code="404">Le forfait n'existe pas.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType<IReadOnlyList<ForfaitDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<ForfaitDto>>> Supprimer(
        Guid id, [FromServices] SupprimerForfait supprimer, CancellationToken ct) =>
        Repondre(await supprimer.ExecuterAsync(id, ct));

    private ActionResult<IReadOnlyList<ForfaitDto>> Repondre(Resultat<IReadOnlyList<ForfaitDto>> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
