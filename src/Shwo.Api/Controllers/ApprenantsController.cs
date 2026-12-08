using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;

namespace Shwo.Api.Controllers;

/// <summary>
/// Le contrôleur ne contient aucune règle : il traduit HTTP en appel de cas d'usage, et le résultat en HTTP.
/// </summary>
[ApiController]
[Route("api/apprenants")]
[Produces("application/json")]
public sealed class ApprenantsController : ControllerBase
{
    /// <summary>Enregistre un nouvel apprenant (US-04).</summary>
    /// <response code="201">L'apprenant est créé. telephoneDejaConnu signale un numéro déjà utilisé.</response>
    /// <response code="404">Le site indiqué n'existe pas.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<ApprenantEnregistre>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApprenantEnregistre>> Enregistrer(
        EnregistrerApprenantCommande commande,
        [FromServices] EnregistrerApprenant enregistrerApprenant,
        CancellationToken ct)
    {
        Resultat<ApprenantEnregistre> resultat = await enregistrerApprenant.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(Obtenir), new { id = resultat.Valeur!.ApprenantId }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Renvoie un apprenant par son identifiant.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<ApprenantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApprenantDto>> Obtenir(
        Guid id,
        [FromServices] ObtenirApprenant obtenirApprenant,
        CancellationToken ct)
    {
        Resultat<ApprenantDto> resultat = await obtenirApprenant.ExecuterAsync(id, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Les inscriptions de l'apprenant, de la plus récente à la plus ancienne, avec le reste à payer.</summary>
    /// <response code="404">L'apprenant n'existe pas, ou appartient à un autre site.</response>
    [HttpGet("{id:guid}/inscriptions")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<IReadOnlyList<InscriptionResumeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<InscriptionResumeDto>>> Inscriptions(
        Guid id,
        [FromServices] ListerInscriptionsApprenant listerInscriptions,
        CancellationToken ct)
    {
        Resultat<IReadOnlyList<InscriptionResumeDto>> resultat = await listerInscriptions.ExecuterAsync(id, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Recherche par nom, prénom ou téléphone (US-05). Au moins 2 caractères, 20 résultats au plus.</summary>
    /// <param name="q">Le texte tapé au guichet, par exemple « mbarga » ou « 677 12 ».</param>
    /// <param name="siteId">Facultatif : limite la recherche à un site.</param>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<IReadOnlyList<ApprenantDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApprenantDto>>> Rechercher(
        [FromQuery] string q,
        [FromQuery] Guid? siteId,
        [FromServices] RechercherApprenants rechercherApprenants,
        CancellationToken ct)
    {
        return Ok(await rechercherApprenants.ExecuterAsync(new RechercherApprenantsRequete(q, siteId), ct));
    }
}
