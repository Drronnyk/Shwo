using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Sessions;

namespace Shwo.Api.Controllers;

/// <summary>Paramètres, onglet Créneaux : les moments de cours du centre (« Matin, 8 h – 10 h 30 »).</summary>
[ApiController]
[Route("api/creneaux")]
[Produces("application/json")]
public sealed class CreneauxController : ControllerBase
{
    /// <summary>Tous les créneaux, dans l'ordre de la journée ; les retirés en dernier.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    public async Task<IReadOnlyList<CreneauDto>> Lister([FromServices] ListerCreneaux lister, CancellationToken ct) =>
        await lister.ExecuterAsync(ct);

    /// <response code="201">Le créneau créé.</response>
    /// <response code="409">Un créneau porte déjà ce nom.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CreneauDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreneauDto>> Creer(SaisieCreneau saisie, [FromServices] CreerCreneau creer, CancellationToken ct)
    {
        Resultat<CreneauDto> resultat = await creer.ExecuterAsync(saisie, ct);
        return resultat.EstSucces
            ? Created($"/api/creneaux/{resultat.Valeur!.Id}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Change le nom ou les heures : toutes les sessions qui l'utilisent suivent.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CreneauDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreneauDto>> Modifier(
        Guid id, SaisieCreneau saisie, [FromServices] ModifierCreneau modifier, CancellationToken ct) =>
        Repondre(await modifier.ExecuterAsync(id, saisie, ct));

    /// <summary>Retire le créneau des choix. Les sessions qui l'utilisent le gardent.</summary>
    [HttpPost("{id:guid}/retrait")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CreneauDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreneauDto>> Retirer(Guid id, [FromServices] ChangerEtatCreneau changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, actif: false, ct));

    /// <summary>Propose de nouveau un créneau retiré.</summary>
    [HttpPost("{id:guid}/remise")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CreneauDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreneauDto>> Remettre(Guid id, [FromServices] ChangerEtatCreneau changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, actif: true, ct));

    private ActionResult<CreneauDto> Repondre(Resultat<CreneauDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
