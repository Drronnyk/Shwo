using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Calendrier;
using Shwo.Application.Common;

namespace Shwo.Api.Controllers;

/// <summary>Paramètres, Calendrier : les jours fériés et les fermetures du centre. Ils informent, sans déplacer aucune date.</summary>
[ApiController]
[Route("api/jours-fermes")]
[Produces("application/json")]
public sealed class JoursFermesController : ControllerBase
{
    /// <summary>Tous les jours fermés, dans l'ordre des dates.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    public async Task<IReadOnlyList<JourFermeDto>> Lister([FromServices] ListerJoursFermes lister, CancellationToken ct) =>
        await lister.ExecuterAsync(ct);

    /// <response code="201">Le jour ou la période de fermeture.</response>
    /// <response code="400">Nom vide, ou fin avant le début.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<JourFermeDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<JourFermeDto>> Creer(SaisieJourFerme saisie, [FromServices] CreerJourFerme creer, CancellationToken ct)
    {
        Resultat<JourFermeDto> resultat = await creer.ExecuterAsync(saisie, ct);
        return resultat.EstSucces
            ? Created($"/api/jours-fermes/{resultat.Valeur!.Id}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<JourFermeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JourFermeDto>> Modifier(
        Guid id, SaisieJourFerme saisie, [FromServices] ModifierJourFerme modifier, CancellationToken ct)
    {
        Resultat<JourFermeDto> resultat = await modifier.ExecuterAsync(id, saisie, ct);
        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Supprimer(Guid id, [FromServices] SupprimerJourFerme supprimer, CancellationToken ct) =>
        await supprimer.ExecuterAsync(id, ct) is Erreur erreur ? this.VersProbleme(erreur) : NoContent();

    /// <summary>
    /// Ajoute les jours fériés du Cameroun de l'année, sauf la fin du Ramadan et la fête du Mouton, dont la date
    /// n'est connue que quelques jours avant. Une date déjà fermée n'est pas ajoutée en double.
    /// </summary>
    /// <response code="200">Tous les jours fermés du centre, les nouveaux compris.</response>
    [HttpPost("feries")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<IReadOnlyList<JourFermeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IReadOnlyList<JourFermeDto>> AjouterFeries(
        AjouterJoursFeriesCommande commande, [FromServices] AjouterJoursFeries ajouter, CancellationToken ct) =>
        await ajouter.ExecuterAsync(commande, ct);
}
