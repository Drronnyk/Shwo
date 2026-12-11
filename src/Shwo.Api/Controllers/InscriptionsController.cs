using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Domain.Inscriptions;

namespace Shwo.Api.Controllers;

/// <summary>Corps de la requête d'enregistrement d'un paiement.</summary>
public sealed record PaiementRequete(decimal Montant, ModePaiement Mode, string? Reference);

/// <summary>Corps de la requête d'annulation d'un paiement.</summary>
public sealed record AnnulationRequete(string Motif);

/// <summary>Corps de la requête de fin d'inscription. Sans date, la fin est aujourd'hui.</summary>
public sealed record FinRequete(DateOnly? DateFin);

[ApiController]
[Route("api/inscriptions")]
[Produces("application/json")]
public sealed class InscriptionsController : ControllerBase
{
    /// <summary>Inscrit un apprenant à une langue et un niveau (US-06).</summary>
    /// <response code="201">L'inscription est créée ; les frais sont dus le premier jour, le prix du niveau à sa fin.</response>
    /// <response code="404">L'apprenant ou le tarif n'existe pas.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Guid>> Inscrire(
        InscrireApprenantCommande commande,
        [FromServices] InscrireApprenant inscrire,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await inscrire.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(Obtenir), new { id = resultat.Valeur }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Situation d'une inscription : échéances, paiements, reste à payer et retards (US-09).</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InscriptionDto>> Obtenir(
        Guid id,
        [FromServices] ObtenirInscription obtenir,
        CancellationToken ct) =>
        Repondre(await obtenir.ExecuterAsync(id, ct));

    /// <summary>Enregistre un paiement, daté du jour (US-08).</summary>
    /// <response code="201">Le paiement est enregistré ; la réponse donne le numéro de reçu, le reste à payer et l'avance.
    /// L'en-tête Location pointe vers le reçu.</response>
    /// <response code="400">Montant invalide, ou référence manquante pour un paiement mobile.</response>
    [HttpPost("{id:guid}/paiements")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<PaiementEnregistre>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaiementEnregistre>> Payer(
        Guid id,
        PaiementRequete requete,
        [FromServices] EnregistrerPaiement payer,
        CancellationToken ct)
    {
        Resultat<PaiementEnregistre> resultat = await payer.ExecuterAsync(
            new EnregistrerPaiementCommande(id, requete.Montant, requete.Mode, requete.Reference), ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(Recu), new { id, paiementId = resultat.Valeur!.PaiementId }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Le reçu numéroté d'un paiement, à imprimer ou à envoyer à l'apprenant (US-11).</summary>
    [HttpGet("{id:guid}/paiements/{paiementId:guid}/recu")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<RecuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecuDto>> Recu(
        Guid id,
        Guid paiementId,
        [FromServices] ObtenirRecu obtenirRecu,
        CancellationToken ct)
    {
        Resultat<RecuDto> resultat = await obtenirRecu.ExecuterAsync(id, paiementId, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Annule un paiement, avec un motif obligatoire (US-10). Le paiement reste visible.</summary>
    /// <response code="409">Le paiement est déjà annulé.</response>
    [HttpPost("{id:guid}/paiements/{paiementId:guid}/annulation")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> AnnulerPaiement(
        Guid id,
        Guid paiementId,
        AnnulationRequete requete,
        [FromServices] AnnulerPaiement annuler,
        CancellationToken ct) =>
        Repondre(await annuler.ExecuterAsync(new AnnulerPaiementCommande(id, paiementId, requete.Motif), ct));

    /// <summary>Suspend une inscription active (US-07). Les mois suivants ne sont plus facturés.</summary>
    /// <response code="409">L'inscription n'est pas active.</response>
    [HttpPost("{id:guid}/suspension")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> Suspendre(
        Guid id,
        [FromServices] ChangerStatutInscription statut,
        CancellationToken ct) =>
        Repondre(await statut.SuspendreAsync(id, ct));

    /// <summary>Reprend une inscription suspendue, à la date du jour (US-07).</summary>
    /// <response code="409">L'inscription n'est pas suspendue.</response>
    [HttpPost("{id:guid}/reprise")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> Reprendre(
        Guid id,
        [FromServices] ChangerStatutInscription statut,
        CancellationToken ct) =>
        Repondre(await statut.ReprendreAsync(id, ct));

    /// <summary>Termine une inscription (US-07). Les sommes déjà dues restent à payer.</summary>
    /// <response code="409">L'inscription est déjà terminée.</response>
    [HttpPost("{id:guid}/fin")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<InscriptionDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InscriptionDto>> Terminer(
        Guid id,
        FinRequete requete,
        [FromServices] ChangerStatutInscription statut,
        CancellationToken ct) =>
        Repondre(await statut.TerminerAsync(id, requete.DateFin, ct));

    private ActionResult<InscriptionDto> Repondre(Resultat<InscriptionDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
