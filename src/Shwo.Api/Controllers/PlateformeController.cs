using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;

namespace Shwo.Api.Controllers;

/// <summary>
/// L'administration de la plateforme : les centres de langues clients de Shwo. Réservée à l'administrateur
/// (revendication « admin_plateforme » du jeton). Il voit les centres, pas leurs données.
/// </summary>
[ApiController]
[Route("api/plateforme")]
[Produces("application/json")]
[Authorize(Policy = Politiques.Plateforme)]
public sealed class PlateformeController : ControllerBase
{
    /// <summary>Tous les centres, du plus ancien au plus récent : nom, état, date de création, nombre de sites et d'apprenants.</summary>
    [HttpGet("centres")]
    [ProducesResponseType<IReadOnlyList<CentrePlateformeDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<CentrePlateformeDto>> ListerCentres([FromServices] ListerCentres lister, CancellationToken ct) =>
        await lister.ExecuterAsync(ct);

    /// <summary>Ouvre un centre et y crée son premier directeur, puis envoie à celui-ci l'invitation qui active son compte.</summary>
    /// <response code="201">Le centre et son directeur sont créés.</response>
    /// <response code="400">Nom de centre, forfait, dates, ou adresse e-mail refusés : rien n'est créé.</response>
    /// <response code="409">L'adresse e-mail sert déjà sur la plateforme : rien n'est créé.</response>
    [HttpPost("centres")]
    [ProducesResponseType<CentreCree>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CentreCree>> CreerCentre(
        CreerCentreCommande commande,
        [FromServices] CreerCentre creer,
        CancellationToken ct)
    {
        Resultat<CentreCree> resultat = await creer.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? Created($"/api/plateforme/centres/{resultat.Valeur!.CentreId}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>
    /// Renvoie l'invitation au directeur qui n'a pas encore activé son compte, à la même adresse ou à une adresse corrigée.
    /// Le nouveau lien remplace l'ancien.
    /// </summary>
    /// <response code="400">L'adresse n'est pas valable.</response>
    /// <response code="404">Le centre n'existe pas.</response>
    /// <response code="409">Le directeur a déjà activé son compte, le centre est bloqué, ou l'adresse sert déjà.</response>
    [HttpPost("centres/{id:guid}/invitation")]
    [ProducesResponseType<InvitationRenvoyee>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InvitationRenvoyee>> RenvoyerInvitation(
        Guid id, RenvoyerInvitationRequete requete, [FromServices] InviterDirecteur inviter, CancellationToken ct)
    {
        Resultat<InvitationRenvoyee> resultat = await inviter.RenvoyerAsync(id, requete.Email, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Suspend un centre : ses comptes ne peuvent plus se connecter, leurs jetons sont refusés. Ses données restent.</summary>
    /// <response code="404">Le centre n'existe pas.</response>
    /// <response code="409">C'est le centre de l'administrateur : il s'en couperait lui-même.</response>
    [HttpPost("centres/{id:guid}/suspension")]
    [ProducesResponseType<CentrePlateformeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CentrePlateformeDto>> Suspendre(
        Guid id, [FromServices] ChangerEtatCentre etat, CancellationToken ct) =>
        Repondre(await etat.SuspendreAsync(id, ct));

    /// <summary>Réactive un centre suspendu : ses comptes retrouvent l'accès, tel quel.</summary>
    /// <response code="404">Le centre n'existe pas.</response>
    [HttpPost("centres/{id:guid}/reactivation")]
    [ProducesResponseType<CentrePlateformeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CentrePlateformeDto>> Reactiver(
        Guid id, [FromServices] ChangerEtatCentre etat, CancellationToken ct) =>
        Repondre(await etat.ReactiverAsync(id, ct));

    /// <summary>Donne un abonnement au centre, ou remplace le sien : renouveler, changer de forfait, corriger une date.</summary>
    /// <response code="400">Forfait inconnu, ou date de fin qui ne suit pas la date de début : rien n'est changé.</response>
    /// <response code="404">Le centre n'existe pas.</response>
    [HttpPut("centres/{id:guid}/abonnement")]
    [ProducesResponseType<CentrePlateformeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CentrePlateformeDto>> DefinirAbonnement(
        Guid id, SaisieAbonnement saisie, [FromServices] DefinirAbonnement definir, CancellationToken ct) =>
        Repondre(await definir.ExecuterAsync(id, saisie, ct));

    private ActionResult<CentrePlateformeDto> Repondre(Resultat<CentrePlateformeDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}

/// <param name="Email">L'adresse du directeur, éventuellement corrigée.</param>
public sealed record RenvoyerInvitationRequete(string? Email);
