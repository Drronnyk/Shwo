using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Examens;

namespace Shwo.Api.Controllers;

/// <summary>Ce qui se corrige sur un examen ; sa langue et son niveau ne changent plus.</summary>
public sealed record ModificationExamenRequete(string Nom, string? Organisme);

/// <summary>
/// L'onglet Certifications et examens : le catalogue des examens que le centre prépare, langue par langue.
/// Le directeur le tient ; la secrétaire le consulte pour ouvrir ses sessions de préparation.
/// </summary>
[ApiController]
[Route("api/examens")]
[Produces("application/json")]
public sealed class ExamensController : ControllerBase
{
    /// <summary>Tout le catalogue, les examens proposés d'abord.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    public async Task<IReadOnlyList<ExamenDto>> Lister([FromServices] ListerExamens lister, CancellationToken ct) =>
        await lister.ExecuterAsync(ct);

    /// <response code="201">L'examen créé.</response>
    /// <response code="404">La langue n'existe pas.</response>
    /// <response code="409">Le même nom existe déjà dans cette langue à ce niveau.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<ExamenDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExamenDto>> Creer(CreerExamenCommande commande, [FromServices] CreerExamen creer, CancellationToken ct)
    {
        Resultat<ExamenDto> resultat = await creer.ExecuterAsync(commande, ct);
        return resultat.EstSucces
            ? Created($"/api/examens/{resultat.Valeur!.Id}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Corrige le nom ou l'organisme. Les reçus déjà émis gardent l'ancien nom.</summary>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<ExamenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExamenDto>> Modifier(
        Guid id, ModificationExamenRequete requete, [FromServices] ModifierExamen modifier, CancellationToken ct) =>
        Repondre(await modifier.ExecuterAsync(new ModifierExamenCommande(id, requete.Nom, requete.Organisme), ct));

    /// <summary>Retire un examen : plus de nouvelle session de préparation. Celles en cours continuent.</summary>
    [HttpPost("{id:guid}/retrait")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<ExamenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExamenDto>> Retirer(Guid id, [FromServices] ChangerCatalogueExamen changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, actif: false, ct));

    /// <summary>Remet au catalogue un examen retiré.</summary>
    [HttpPost("{id:guid}/remise")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<ExamenDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ExamenDto>> Remettre(Guid id, [FromServices] ChangerCatalogueExamen changer, CancellationToken ct) =>
        Repondre(await changer.ExecuterAsync(id, actif: true, ct));

    private ActionResult<ExamenDto> Repondre(Resultat<ExamenDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
