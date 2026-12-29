using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Sessions;

namespace Shwo.Api.Controllers;

/// <summary>
/// Les sessions : les groupes auxquels on inscrit les apprenants. Le directeur les gère sur tous les sites,
/// la secrétaire sur le sien.
/// </summary>
[ApiController]
[Route("api/sessions")]
[Produces("application/json")]
[Authorize(Policy = Politiques.Secretariat)]
public sealed class SessionsController : ControllerBase
{
    /// <summary>Les sessions d'un site, de la plus proche à la plus lointaine.</summary>
    /// <param name="siteId">Le site voulu. Sans site, le directeur voit tous les sites ; une secrétaire voit le sien.</param>
    /// <param name="terminees">Vrai pour voir aussi les sessions finies.</param>
    /// <param name="lister">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    [HttpGet]
    public async Task<IReadOnlyList<SessionDto>> Lister(
        [FromQuery] Guid? siteId, [FromQuery] bool terminees, [FromServices] ListerSessions lister, CancellationToken ct) =>
        await lister.ExecuterAsync(siteId, terminees, ct);

    /// <summary>Une session et ses inscrits.</summary>
    /// <response code="404">Elle n'existe pas, ou n'est pas dans votre site.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<FicheSessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FicheSessionDto>> Obtenir(Guid id, [FromServices] ObtenirSession obtenir, CancellationToken ct) =>
        Repondre(await obtenir.ExecuterAsync(id, ct));

    /// <summary>Ouvre une session : un cours (langue et niveau) ou une préparation (examen).</summary>
    /// <response code="201">La session créée.</response>
    /// <response code="400">Dates, places, langue ou niveau impossibles.</response>
    /// <response code="403">Le délai des retardataires et le prix d'une préparation sont au directeur.</response>
    /// <response code="409">Site fermé, examen ou créneau retiré.</response>
    [HttpPost]
    [ProducesResponseType<SessionDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SessionDto>> Creer(CreerSessionCommande commande, [FromServices] CreerSession creer, CancellationToken ct)
    {
        Resultat<SessionDto> resultat = await creer.ExecuterAsync(commande, ct);
        return resultat.EstSucces
            ? CreatedAtAction(nameof(Obtenir), new { id = resultat.Valeur!.Id }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Change les réglages d'une session. Les inscrits suivent les nouvelles dates.</summary>
    /// <response code="409">Moins de places que d'inscrits, ou une fin avant l'arrivée d'un inscrit.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<SessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SessionDto>> Modifier(
        Guid id, ReglagesSession reglages, [FromServices] ModifierSession modifier, CancellationToken ct) =>
        Repondre(await modifier.ExecuterAsync(id, reglages, ct));

    /// <summary>Supprime une session créée par erreur, qui n'a jamais eu d'inscrit.</summary>
    /// <response code="204">Elle est supprimée.</response>
    /// <response code="404">Elle n'existe pas, ou n'est pas dans votre site.</response>
    /// <response code="409">Elle a déjà eu un inscrit.</response>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Supprimer(Guid id, [FromServices] SupprimerSession supprimer, CancellationToken ct)
    {
        Resultat<bool> resultat = await supprimer.ExecuterAsync(id, ct);
        return resultat.EstSucces ? NoContent() : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Ferme les inscriptions avant l'heure. Les inscrits continuent leur cours.</summary>
    [HttpPost("{id:guid}/fermeture")]
    [ProducesResponseType<SessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SessionDto>> Fermer(Guid id, [FromServices] ChangerInscriptionsSession changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, ouvertes: false, ct));

    /// <summary>Rouvre les inscriptions.</summary>
    [HttpPost("{id:guid}/reouverture")]
    [ProducesResponseType<SessionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SessionDto>> Rouvrir(Guid id, [FromServices] ChangerInscriptionsSession changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, ouvertes: true, ct));

    private ActionResult<T> Repondre<T>(Resultat<T> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
