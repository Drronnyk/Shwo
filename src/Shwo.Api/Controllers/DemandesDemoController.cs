using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;

namespace Shwo.Api.Controllers;

/// <summary>Le formulaire « Demander une démo » de la page d'accueil publique.</summary>
[ApiController]
[Route("api/demandes-demo")]
[Produces("application/json")]
public sealed class DemandesDemoController : ControllerBase
{
    /// <summary>Transmet la demande par e-mail à l'équipe de la plateforme.</summary>
    /// <response code="202">Demande transmise.</response>
    /// <response code="400">Adresse invalide, ou e-mail impossible à envoyer.</response>
    /// <response code="429">Trop de demandes en peu de temps.</response>
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(LimitesDebit.DemandesDemo)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> Demander(DemanderDemoCommande commande, [FromServices] DemanderDemo demander, CancellationToken ct)
    {
        Resultat<bool> resultat = await demander.ExecuterAsync(commande, ct);

        return resultat.EstSucces ? Accepted() : this.VersProbleme(resultat.Erreur!);
    }
}
