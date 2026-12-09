using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Sites;

namespace Shwo.Api.Controllers;

/// <summary>Le nouveau nom et la nouvelle ville d'un site.</summary>
public sealed record ModifierSiteRequete(string Nom, string Ville);

[ApiController]
[Route("api/sites")]
[Produces("application/json")]
public sealed class SitesController : ControllerBase
{
    /// <summary>Liste les sites, par ordre alphabétique. Une secrétaire ou un enseignant ne voit que le sien.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    public async Task<IReadOnlyList<SiteDto>> Lister([FromServices] ListerSites listerSites, CancellationToken ct) =>
        await listerSites.ExecuterAsync(ct);

    /// <summary>Crée un site du centre (US-01).</summary>
    /// <response code="201">Le site est créé. L'en-tête Location contient son adresse.</response>
    /// <response code="409">Un site porte déjà ce nom.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Creer(
        CreerSiteCommande commande,
        [FromServices] CreerSite creerSite,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await creerSite.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? Created($"/api/sites/{resultat.Valeur}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Corrige le nom ou la ville d'un site (US-01).</summary>
    /// <response code="200">Le site modifié.</response>
    /// <response code="400">Le nom ou la ville est vide ou trop long.</response>
    /// <response code="404">Le site n'existe pas.</response>
    /// <response code="409">Un autre site porte déjà ce nom.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<SiteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SiteDto>> Modifier(
        Guid id,
        ModifierSiteRequete requete,
        [FromServices] ModifierSite modifierSite,
        CancellationToken ct)
    {
        Resultat<SiteDto> resultat = await modifierSite.ExecuterAsync(
            new ModifierSiteCommande(id, requete.Nom, requete.Ville), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }
}
