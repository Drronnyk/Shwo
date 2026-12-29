using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Impayes;
using Shwo.Application.Relances;

namespace Shwo.Api.Controllers;

[ApiController]
[Route("api/impayes")]
[Produces("application/json")]
public sealed class ImpayesController : ControllerBase
{
    /// <summary>
    /// Les dossiers en retard de paiement (frais après 7 jours, solde du niveau après la fin du niveau), du plus ancien retard au plus récent.
    /// </summary>
    /// <param name="siteId">Le site voulu. Sans site, le directeur voit tous les sites.
    /// Une secrétaire voit toujours le sien, quel que soit le site demandé.</param>
    /// <param name="lister">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<ListeImpayesDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ListeImpayesDto>> Lister(
        [FromQuery] Guid? siteId,
        [FromServices] ListerImpayes lister,
        CancellationToken ct) =>
        Ok(await lister.ExecuterAsync(new ListerImpayesRequete(siteId), ct));

    /// <summary>Le message de relance d'un dossier, déjà rempli : rien n'est envoyé.</summary>
    /// <response code="404">Dossier inconnu, ou d'un autre site pour une secrétaire.</response>
    /// <response code="409">Rien n'est en retard sur ce dossier.</response>
    [HttpGet("{inscriptionId:guid}/relance")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<RelanceDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RelanceDto>> PreparerRelance(
        Guid inscriptionId, [FromServices] PreparerRelance preparer, CancellationToken ct)
    {
        Resultat<RelanceDto> resultat = await preparer.ExecuterAsync(inscriptionId, ct);
        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Envoie la relance à l'apprenant, avec le message relu par la personne connectée.</summary>
    /// <response code="400">Message vide ou trop long.</response>
    /// <response code="409">Rien n'est en retard, pas d'e-mail, ou l'e-mail n'a pas pu partir : le dossier n'est pas noté relancé.</response>
    [HttpPost("{inscriptionId:guid}/relance")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<RelanceEnvoyeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RelanceEnvoyeeDto>> EnvoyerRelance(
        Guid inscriptionId, EnvoyerRelanceCommande commande, [FromServices] EnvoyerRelance envoyer, CancellationToken ct)
    {
        Resultat<RelanceEnvoyeeDto> resultat = await envoyer.ExecuterAsync(inscriptionId, commande, ct);
        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Note une relance faite par WhatsApp, depuis le téléphone de la personne connectée.</summary>
    /// <response code="404">Dossier inconnu, ou d'un autre site pour une secrétaire.</response>
    /// <response code="409">Rien n'est en retard sur ce dossier.</response>
    [HttpPost("{inscriptionId:guid}/relance/whatsapp")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<RelanceEnvoyeeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RelanceEnvoyeeDto>> NoterRelanceWhatsApp(
        Guid inscriptionId, [FromServices] NoterRelanceWhatsApp noter, CancellationToken ct)
    {
        Resultat<RelanceEnvoyeeDto> resultat = await noter.ExecuterAsync(inscriptionId, ct);
        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }
}
