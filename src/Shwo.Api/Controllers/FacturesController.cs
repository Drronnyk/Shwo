using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Domain.Plateforme;

namespace Shwo.Api.Controllers;

/// <summary>Les factures d'abonnement : l'administrateur de la plateforme les voit toutes, un directeur seulement celles de son centre.</summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
public sealed class FacturesController : ControllerBase
{
    /// <summary>Les factures de tous les centres, de la plus récente à la plus ancienne.</summary>
    [HttpGet("plateforme/factures")]
    [Authorize(Policy = Politiques.Plateforme)]
    public async Task<IReadOnlyList<FactureDto>> Lister([FromServices] ListerFactures lister, CancellationToken ct) =>
        await lister.ToutesAsync(ct);

    /// <summary>Note le paiement : le centre est débloqué et le mois suivant s'ouvre. Renvoie toutes les factures à jour.</summary>
    /// <response code="409">La facture est déjà réglée, ou annulée.</response>
    [HttpPost("plateforme/factures/{id:guid}/reglement")]
    [Authorize(Policy = Politiques.Plateforme)]
    [ProducesResponseType<IReadOnlyList<FactureDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<IReadOnlyList<FactureDto>>> Regler(
        Guid id, ReglerFactureCommande commande, [FromServices] ReglerFacture regler, CancellationToken ct)
    {
        Resultat<IReadOnlyList<FactureDto>> resultat = await regler.ExecuterAsync(id, commande, ct);
        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    [HttpGet("plateforme/factures/{id:guid}/pdf")]
    [Authorize(Policy = Politiques.Plateforme)]
    [Produces("application/pdf", "application/json")]
    public async Task<ActionResult> Pdf(Guid id, [FromServices] ImprimerFacture imprimer, CancellationToken ct) =>
        this.VersFichier(await imprimer.PourAdministrateurAsync(id, ct));

    /// <summary>Les coordonnées imprimées en tête des factures, le taux de TVA et la façon de payer.</summary>
    [HttpGet("plateforme/emetteur-factures")]
    [Authorize(Policy = Politiques.Plateforme)]
    public async Task<CoordonneesEmetteur> LireEmetteur([FromServices] ReglerEmetteur emetteur, CancellationToken ct) =>
        await emetteur.LireAsync(ct);

    [HttpPut("plateforme/emetteur-factures")]
    [Authorize(Policy = Politiques.Plateforme)]
    [ProducesResponseType<CoordonneesEmetteur>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<CoordonneesEmetteur> ModifierEmetteur(
        CoordonneesEmetteur saisie, [FromServices] ReglerEmetteur emetteur, CancellationToken ct) =>
        await emetteur.ExecuterAsync(saisie, ct);

    /// <summary>Les factures du centre du directeur. Ouvert même à l'échéance : il faut pouvoir lire ce qu'on doit payer.</summary>
    [HttpGet("centre/factures")]
    [Authorize(Policy = Politiques.Direction)]
    [SansAbonnement]
    public async Task<IReadOnlyList<FactureDto>> DeMonCentre([FromServices] ListerFactures lister, CancellationToken ct) =>
        await lister.DeMonCentreAsync(ct);

    /// <response code="404">La facture n'existe pas, ou c'est celle d'un autre centre.</response>
    [HttpGet("centre/factures/{id:guid}/pdf")]
    [Authorize(Policy = Politiques.Direction)]
    [SansAbonnement]
    [Produces("application/pdf", "application/json")]
    public async Task<ActionResult> PdfDeMonCentre(Guid id, [FromServices] ImprimerFacture imprimer, CancellationToken ct) =>
        this.VersFichier(await imprimer.DeMonCentreAsync(id, ct));
}
