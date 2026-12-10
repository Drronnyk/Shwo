using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Referentiel;

namespace Shwo.Api.Controllers;

/// <summary>La nouvelle mensualité d'un tarif, en FCFA.</summary>
public sealed record ModifierTarifRequete(decimal Mensualite);

[ApiController]
[Route("api/tarifs")]
[Produces("application/json")]
public sealed class TarifsController : ControllerBase
{
    /// <summary>Fixe la mensualité d'une langue à un niveau, dans un site (US-03).</summary>
    /// <response code="201">Le tarif est créé.</response>
    /// <response code="400">La mensualité est invalide (nulle, négative, avec des centimes).</response>
    /// <response code="404">La langue ou le site n'existe pas.</response>
    /// <response code="409">Un tarif existe déjà pour cette langue à ce niveau sur ce site.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Creer(
        CreerTarifCommande commande,
        [FromServices] CreerTarif creerTarif,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await creerTarif.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? Created($"/api/tarifs/{resultat.Valeur}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Change la mensualité d'un tarif (US-03).</summary>
    /// <remarks>Les inscriptions déjà créées gardent l'ancien tarif : il a été copié à l'inscription.</remarks>
    /// <response code="200">Le tarif modifié.</response>
    /// <response code="400">La mensualité est invalide (nulle, négative, avec des centimes).</response>
    /// <response code="404">Le tarif n'existe pas.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<TarifDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TarifDto>> Modifier(
        Guid id,
        ModifierTarifRequete requete,
        [FromServices] ModifierTarif modifierTarif,
        CancellationToken ct)
    {
        Resultat<TarifDto> resultat = await modifierTarif.ExecuterAsync(
            new ModifierTarifCommande(id, requete.Mensualite), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Liste les tarifs en vigueur.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<IReadOnlyList<TarifDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<TarifDto>> Lister([FromServices] ListerTarifs listerTarifs, CancellationToken ct) =>
        await listerTarifs.ExecuterAsync(ct);
}
