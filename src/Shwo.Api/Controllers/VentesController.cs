using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Recus;
using Shwo.Application.Ventes;
using Shwo.Domain.Inscriptions;

namespace Shwo.Api.Controllers;

/// <summary>Une vente au comptoir. L'acheteur, apprenant ou client, se désigne par sa fiche.</summary>
public sealed record VenteComptoirRequete(
    Guid SiteId, Guid DocumentId, Guid? ApprenantId, int Quantite, ModePaiement Mode, string? Reference,
    bool ReferencePartagee = false);

/// <summary>Une personne qui achète sans être apprenante.</summary>
public sealed record ClientRequete(string Nom, string Prenom, string Telephone, Guid SiteId);

/// <summary>
/// La vente au comptoir, sans inscription : « Vendre un document » dans l'onglet Documents.
/// Une vente liée à un dossier passe toujours par POST /api/inscriptions/{id}/ventes.
/// </summary>
[ApiController]
[Route("api/ventes")]
[Produces("application/json")]
[Authorize(Policy = Politiques.Secretariat)]
public sealed class VentesController : ControllerBase
{
    /// <summary>Les apprenants et les clients à qui vendre, 20 au plus, par ordre alphabétique.</summary>
    /// <param name="q">Le nom ou un morceau du téléphone. Vide : les premiers de la liste.</param>
    /// <param name="siteId">Le site voulu. Une secrétaire voit toujours le sien.</param>
    /// <param name="rechercher">Le cas d'usage, fourni par l'injection de dépendances.</param>
    /// <param name="ct">Annulation de la requête.</param>
    [HttpGet("acheteurs")]
    public async Task<IReadOnlyList<AcheteurDto>> Acheteurs(
        [FromQuery] string? q, [FromQuery] Guid? siteId, [FromServices] RechercherAcheteurs rechercher, CancellationToken ct) =>
        await rechercher.ExecuterAsync(new RechercherAcheteursRequete(q, siteId), ct);

    /// <summary>Enregistre un client : son nom et son téléphone suffisent.</summary>
    /// <response code="400">Nom, prénom ou téléphone manquant ou invalide.</response>
    /// <response code="404">Le site n'existe pas, ou n'est pas le vôtre.</response>
    /// <response code="409">Cette personne est déjà enregistrée avec ce numéro, ou le site est fermé.</response>
    [HttpPost("clients")]
    [ProducesResponseType<AcheteurDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AcheteurDto>> EnregistrerClient(
        ClientRequete requete, [FromServices] EnregistrerClient enregistrer, CancellationToken ct)
    {
        Resultat<AcheteurDto> resultat = await enregistrer.ExecuterAsync(
            new EnregistrerClientCommande(requete.Nom, requete.Prenom, requete.Telephone, requete.SiteId), ct);
        return resultat.EstSucces
            ? StatusCode(StatusCodes.Status201Created, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Vend un document payé comptant : les exemplaires sortent aussitôt du stock du site.</summary>
    /// <response code="201">La vente est enregistrée. L'en-tête Location pointe vers le reçu.</response>
    /// <response code="400">Acheteur manquant, quantité invalide, ou référence manquante.</response>
    /// <response code="404">Le site, le document ou l'acheteur n'existe pas (ou n'est pas de votre site).</response>
    /// <response code="409">Pas assez d'exemplaires dans le site, document retiré, ou site fermé.</response>
    [HttpPost]
    [ProducesResponseType<VenteEnregistree>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VenteEnregistree>> Vendre(
        VenteComptoirRequete requete, [FromServices] VendreAuComptoir vendre, CancellationToken ct)
    {
        Resultat<VenteEnregistree> resultat = await vendre.ExecuterAsync(
            new VendreAuComptoirCommande(
                requete.SiteId, requete.DocumentId, requete.ApprenantId, requete.Quantite, requete.Mode, requete.Reference,
                requete.ReferencePartagee),
            ct);
        return resultat.EstSucces
            ? CreatedAtAction(nameof(Recu), new { id = resultat.Valeur!.VenteId }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Le reçu numéroté d'une vente au comptoir.</summary>
    [HttpGet("{id:guid}/recu")]
    [ProducesResponseType<RecuVenteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecuVenteDto>> Recu(Guid id, [FromServices] ObtenirRecuVenteComptoir obtenir, CancellationToken ct) =>
        Repondre(await obtenir.ExecuterAsync(id, ct));

    /// <summary>Le reçu en PDF, dans le style choisi par le centre.</summary>
    [HttpGet("{id:guid}/recu/pdf")]
    [Produces("application/pdf", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RecuPdf(Guid id, [FromServices] ImprimerRecuVenteComptoir imprimer, CancellationToken ct) =>
        this.VersFichier(await imprimer.ExecuterAsync(id, FormatRecu.Pdf, ct));

    /// <summary>La même feuille en PNG, pour l'écran.</summary>
    [HttpGet("{id:guid}/recu/image")]
    [Produces("image/png", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> RecuImage(Guid id, [FromServices] ImprimerRecuVenteComptoir imprimer, CancellationToken ct) =>
        this.VersFichier(await imprimer.ExecuterAsync(id, FormatRecu.Image, ct));

    /// <summary>Annule une vente, avec un motif obligatoire : elle reste visible, et les exemplaires reviennent en stock.</summary>
    /// <response code="409">La vente est déjà annulée.</response>
    [HttpPost("{id:guid}/annulation")]
    [ProducesResponseType<RecuVenteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RecuVenteDto>> Annuler(
        Guid id, AnnulationRequete requete, [FromServices] AnnulerVenteComptoir annuler, CancellationToken ct) =>
        Repondre(await annuler.ExecuterAsync(new AnnulerVenteComptoirCommande(id, requete.Motif), ct));

    private ActionResult<RecuVenteDto> Repondre(Resultat<RecuVenteDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
