using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Abstractions;
using Shwo.Application.Plateforme;

namespace Shwo.Api.Controllers;

/// <param name="Version">Change quand l'accès du centre a pu changer. Sans autre signification.</param>
public sealed record VersionAcces(string Version);

/// <summary>L'accès du centre à Shwo, pour afficher le blocage au moment où il arrive.</summary>
[ApiController]
[Route("api/acces")]
[Produces("application/json")]
public sealed class AccesController : ControllerBase
{
    /// <summary>Plus court que la patience des relais de l'hébergeur, qui coupent une requête trop longue.</summary>
    private static readonly TimeSpan Attente = TimeSpan.FromSeconds(25);

    /// <summary>Le centre a-t-il accès à Shwo ?</summary>
    /// <response code="204">Oui.</response>
    /// <response code="402">Non : centre bloqué, ou abonnement terminé.</response>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status402PaymentRequired)]
    public IActionResult Verifier() => NoContent(); // le contrôle est fait avant, par AbonnementRequis

    /// <summary>
    /// Attend un changement d'accès du centre, 25 secondes au plus. Ne lit jamais la base : la réponse ne dit rien d'autre
    /// que « vérifiez ».
    /// </summary>
    /// <param name="connue">La dernière version reçue. Absente ou dépassée : la réponse est immédiate.</param>
    [HttpGet("changements")]
    [SansAbonnement]
    [SansLectureDuCompte]
    [ProducesResponseType<VersionAcces>(StatusCodes.Status200OK)]
    public async Task<ActionResult<VersionAcces>> Changements(
        string? connue,
        [FromServices] SignalAcces signal,
        [FromServices] ICentreCourant centre,
        [FromServices] IHostApplicationLifetime vie,
        CancellationToken ct)
    {
        // Les écrans en attente ne doivent pas retarder l'arrêt de l'API pendant une mise à jour.
        using CancellationTokenSource arret = CancellationTokenSource.CreateLinkedTokenSource(ct, vie.ApplicationStopping);
        try
        {
            return new VersionAcces(await signal.AttendreAsync(centre.CentreId ?? Guid.Empty, connue, Attente, arret.Token));
        }
        catch (OperationCanceledException)
        {
            // Écran fermé, ou API qui s'arrête : rien n'a changé. L'écran encore ouvert redemandera à la nouvelle API.
            return new VersionAcces(connue ?? string.Empty);
        }
    }
}
