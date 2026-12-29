using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Encaissements;
using Shwo.Domain.Referentiel;

namespace Shwo.Api.Controllers;

/// <summary>
/// L'onglet Encaissements : le journal des paiements reçus, et l'assistant qui retrouve qui doit encore payer.
/// Le paiement lui-même s'enregistre sur l'inscription (POST /api/inscriptions/{id}/paiements).
/// </summary>
[ApiController]
[Route("api/encaissements")]
[Produces("application/json")]
public sealed class EncaissementsController : ControllerBase
{
    /// <summary>
    /// Les encaissements valides, du plus récent au plus ancien, avec le solde qui restait après chacun.
    /// Une secrétaire voit toujours son site, quel que soit le site demandé.
    /// </summary>
    /// <param name="siteId">Le site voulu. Sans site, le directeur voit tous les sites.</param>
    /// <param name="texte">Le nom, le prénom ou un morceau du téléphone de l'apprenant.</param>
    /// <param name="du">Premier jour de la période (AAAA-MM-JJ), inclus.</param>
    /// <param name="au">Dernier jour de la période (AAAA-MM-JJ), inclus.</param>
    /// <param name="langueId">Seulement les encaissements de cette langue.</param>
    /// <param name="niveau">Seulement ceux de ce niveau (A1 à C2).</param>
    /// <param name="apprenantId">Seulement les paiements de cet apprenant (onglet Paiements de sa fiche).</param>
    /// <param name="page">À partir de 1.</param>
    /// <param name="taille">15, 25 ou 50 lignes par page.</param>
    /// <param name="lister">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    /// <response code="200">Une page d'encaissements, le nombre total et le montant total filtrés.</response>
    /// <response code="400">Période à l'envers.</response>
    [HttpGet]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<PageEncaissementsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PageEncaissementsDto>> Lister(
        [FromQuery] Guid? siteId,
        [FromQuery] string? texte,
        [FromQuery] DateOnly? du,
        [FromQuery] DateOnly? au,
        [FromQuery] Guid? langueId,
        [FromQuery] Niveau? niveau,
        [FromQuery] Guid? apprenantId,
        [FromServices] ListerEncaissements lister,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int taille = 15)
    {
        Resultat<PageEncaissementsDto> resultat = await lister.ExecuterAsync(
            new ListerEncaissementsRequete(siteId, texte, du, au, langueId, niveau, apprenantId, page, taille), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>
    /// Pour une langue et un niveau, les apprenants du site qui doivent encore payer, par ordre alphabétique.
    /// </summary>
    /// <param name="langueId">La langue choisie.</param>
    /// <param name="niveau">Le niveau choisi (A1 à C2).</param>
    /// <param name="siteId">Le site voulu. Une secrétaire voit toujours le sien.</param>
    /// <param name="lister">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    /// <response code="200">Les apprenants avec ce qui leur reste à payer.</response>
    /// <response code="400">Langue manquante.</response>
    [HttpGet("a-encaisser")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<IReadOnlyList<ApprenantAEncaisserDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ApprenantAEncaisserDto>>> AEncaisser(
        [FromQuery] Guid langueId,
        [FromQuery] Niveau niveau,
        [FromQuery] Guid? siteId,
        [FromServices] ListerAEncaisser lister,
        CancellationToken ct)
    {
        Resultat<IReadOnlyList<ApprenantAEncaisserDto>> resultat = await lister.ExecuterAsync(
            new ListerAEncaisserRequete(siteId, langueId, niveau), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Le point de caisse d'un jour : les totaux par mode et par personne, et chaque opération.</summary>
    /// <param name="siteId">Le site voulu. Une secrétaire voit toujours le sien.</param>
    /// <param name="date">Le jour (AAAA-MM-JJ). Par défaut, aujourd'hui.</param>
    /// <param name="obtenir">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    [HttpGet("point-de-caisse")]
    [Authorize(Policy = Politiques.Secretariat)]
    public async Task<PointDeCaisseDto> PointDeCaisse(
        [FromQuery] Guid? siteId, [FromQuery] DateOnly? date, [FromServices] ObtenirPointDeCaisse obtenir, CancellationToken ct) =>
        await obtenir.ExecuterAsync(new PointDeCaisseRequete(siteId, date), ct);
}
