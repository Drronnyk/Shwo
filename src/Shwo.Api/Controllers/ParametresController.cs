using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Referentiel;

namespace Shwo.Api.Controllers;

/// <summary>Les réglages du centre entier.</summary>
[ApiController]
[Route("api/parametres")]
[Produces("application/json")]
public sealed class ParametresController : ControllerBase
{
    /// <summary>Les réglages du centre : les frais d'inscription, communs à toutes les langues.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<ParametresCentreDto>(StatusCodes.Status200OK)]
    public async Task<ParametresCentreDto> Obtenir([FromServices] ObtenirParametresCentre obtenir, CancellationToken ct) =>
        await obtenir.ExecuterAsync(ct);

    /// <summary>Fixe les frais d'inscription du centre, en FCFA. Zéro : pas de frais.</summary>
    /// <remarks>Les inscriptions déjà faites gardent leurs frais.</remarks>
    /// <response code="200">Les réglages à jour.</response>
    /// <response code="400">Le montant est négatif ou a des centimes.</response>
    [HttpPut("frais-inscription")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<ParametresCentreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ParametresCentreDto> ModifierFrais(
        ModifierFraisInscriptionCommande commande,
        [FromServices] ModifierFraisInscription modifier,
        CancellationToken ct) =>
        await modifier.ExecuterAsync(commande, ct);
}
