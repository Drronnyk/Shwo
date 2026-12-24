using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;

namespace Shwo.Api.Controllers;

/// <summary>
/// L'espace apprenant (US-12) : l'apprenant connecté consulte son propre dossier, en lecture seule.
/// </summary>
/// <remarks>
/// Les routes réutilisent les cas d'usage du guichet. L'Id de l'apprenant vient toujours du jeton, jamais
/// de l'URL ; et le périmètre (IPerimetreUtilisateur.ApprenantImpose) refuse en plus tout dossier qui
/// n'est pas le sien, comme deuxième barrière.
/// </remarks>
[ApiController]
[Route("api/moi")]
[Produces("application/json")]
[Authorize(Policy = Politiques.EspaceApprenant)]
public sealed class MoiController : ControllerBase
{
    /// <summary>Ma fiche : nom, téléphone, e-mail, langue d'interface, profil.</summary>
    [HttpGet]
    [ProducesResponseType<ApprenantDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApprenantDto>> Fiche([FromServices] ObtenirApprenant obtenir, CancellationToken ct) =>
        Repondre(await obtenir.ExecuterAsync(ApprenantId(), avecPiece: true, ct));

    /// <summary>Mes inscriptions, de la plus récente à la plus ancienne, avec le reste à payer.</summary>
    [HttpGet("inscriptions")]
    [ProducesResponseType<IReadOnlyList<InscriptionResumeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InscriptionResumeDto>>> Inscriptions(
        [FromServices] ListerInscriptionsApprenant lister,
        CancellationToken ct) =>
        Repondre(await lister.ExecuterAsync(ApprenantId(), ct));

    /// <summary>Le détail d'une de mes inscriptions : échéances, paiements, retards.</summary>
    /// <response code="404">L'inscription n'existe pas, ou n'est pas la mienne.</response>
    [HttpGet("inscriptions/{id:guid}")]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InscriptionDto>> Inscription(
        Guid id,
        [FromServices] ObtenirInscription obtenir,
        CancellationToken ct) =>
        Repondre(await obtenir.ExecuterAsync(id, ct));

    /// <summary>Le reçu d'un de mes paiements.</summary>
    /// <response code="404">L'inscription ou le paiement n'existe pas, ou n'est pas le mien.</response>
    [HttpGet("inscriptions/{id:guid}/paiements/{paiementId:guid}/recu")]
    [ProducesResponseType<RecuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecuDto>> Recu(
        Guid id,
        Guid paiementId,
        [FromServices] ObtenirRecu obtenir,
        CancellationToken ct) =>
        Repondre(await obtenir.ExecuterAsync(id, paiementId, ct));

    /// <summary>L'apprenant connecté, lu dans son jeton (la politique EspaceApprenant garantit sa présence).</summary>
    private Guid ApprenantId() => Guid.Parse(User.FindFirst("apprenant_id")!.Value);

    private ActionResult<T> Repondre<T>(Resultat<T> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
