using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Sites;
using Shwo.Infrastructure.Identite;

namespace Shwo.Api.Controllers;

/// <summary>
/// Toutes les informations d'un site. Ce qui n'est pas envoyé est effacé (adresse, téléphone, responsable, horaires).
/// </summary>
public sealed record ModifierSiteRequete(
    string Nom,
    string Ville,
    string? Adresse = null,
    string? Telephone = null,
    Guid? ResponsableId = null,
    IReadOnlyList<HoraireDto>? Horaires = null);

/// <summary>Un point, en degrés décimaux. Les deux sont obligatoires : une coordonnée oubliée ne vaut pas 0.</summary>
public sealed record PointRequete([Required] decimal? Latitude, [Required] decimal? Longitude);

/// <summary>Où est le site : pays, ville, et le point exact (null : pas sur la carte).</summary>
public sealed record LocaliserSiteRequete([Required] string Pays, [Required] string Ville, PointRequete? Position = null);

/// <summary>Ce dont le front a besoin pour dessiner la carte. CleGoogle null : il affiche OpenStreetMap.</summary>
public sealed record ConfigurationCarte(string? CleGoogle);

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

    /// <summary>
    /// Chaque site d'un coup d'œil : apprenants actifs, cours en cours, secrétaires et enseignants, responsable.
    /// </summary>
    [HttpGet("apercu")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<IReadOnlyList<ApercuSiteDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<ApercuSiteDto>> Apercu([FromServices] ApercuSites apercu, CancellationToken ct) =>
        await apercu.ExecuterAsync(ct);

    /// <summary>
    /// Ferme un site : plus de nouveaux apprenants, inscriptions, comptes ni membres du personnel. Ses données restent.
    /// </summary>
    /// <response code="404">Le site n'existe pas.</response>
    /// <response code="409">C'est le dernier site ouvert du centre.</response>
    [HttpPost("{id:guid}/fermeture")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<SiteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SiteDto>> Fermer(Guid id, [FromServices] ChangerEtatSite etat, CancellationToken ct) =>
        Repondre(await etat.FermerAsync(id, ct));

    /// <summary>Rouvre un site fermé : il accepte de nouveau inscriptions et comptes.</summary>
    /// <response code="404">Le site n'existe pas.</response>
    [HttpPost("{id:guid}/reouverture")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<SiteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteDto>> Rouvrir(Guid id, [FromServices] ChangerEtatSite etat, CancellationToken ct) =>
        Repondre(await etat.RouvrirAsync(id, ct));

    /// <summary>Corrige les informations d'un site : nom, ville, adresse, téléphone, responsable, horaires (US-01).</summary>
    /// <response code="200">Le site modifié.</response>
    /// <response code="400">Un champ vide ou trop long, un téléphone ou des horaires invalides, un responsable d'un autre site.</response>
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
            new ModifierSiteCommande(
                id, requete.Nom, requete.Ville, requete.Adresse, requete.Telephone, requete.ResponsableId, requete.Horaires),
            ct);

        return Repondre(resultat);
    }

    /// <summary>La clé Google Maps de la carte des sites, si elle est configurée.</summary>
    /// <remarks>Réservée au directeur, le seul à voir la carte : inutile de la montrer à d'autres.</remarks>
    [HttpGet("carte/configuration")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<ConfigurationCarte>(StatusCodes.Status200OK)]
    public ActionResult<ConfigurationCarte> ConfigurationCarte([FromServices] IOptions<OptionsGoogle> options) =>
        new ConfigurationCarte(string.IsNullOrWhiteSpace(options.Value.CleCartes) ? null : options.Value.CleCartes.Trim());

    /// <summary>Dit où est le site : pays, ville et point exact sur la carte. Sans point, le site n'est plus sur la carte.</summary>
    /// <response code="200">Le site, avec sa nouvelle localisation.</response>
    /// <response code="400">Le pays ou la ville manque, ou une coordonnée manque ou sort du globe.</response>
    /// <response code="404">Le site n'existe pas.</response>
    [HttpPut("{id:guid}/localisation")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<SiteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SiteDto>> Localiser(
        Guid id, LocaliserSiteRequete requete, [FromServices] LocaliserSite localiser, CancellationToken ct)
    {
        PositionDto? position = requete.Position is { } p ? new PositionDto(p.Latitude!.Value, p.Longitude!.Value) : null;
        return Repondre(await localiser.ExecuterAsync(new LocaliserSiteCommande(id, requete.Pays, requete.Ville, position), ct));
    }

    private ActionResult<SiteDto> Repondre(Resultat<SiteDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
