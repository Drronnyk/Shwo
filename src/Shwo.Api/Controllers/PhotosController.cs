using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Images;
using Shwo.Domain.Images;

namespace Shwo.Api.Controllers;

/// <summary>
/// La photo de chaque fiche, à l'adresse de la fiche suivie de « /photo ». Le même travail pour les quatre sortes de
/// fiches ; seuls changent les droits, identiques à ceux de la fiche : qui la modifie change sa photo.
/// </summary>
/// <remarks>Un PNG, un JPEG ou un WebP de 1 Mo au plus et d'au moins 500 × 500 pixels, dans le champ « fichier ».</remarks>
[ApiController]
[Route("api")]
[Produces("application/json")]
public sealed class PhotosController(ObtenirPhoto obtenir, DefinirPhoto definir, RetirerPhoto retirer) : ControllerBase
{
    /// <summary>Un peu plus que la photo elle-même : l'enveloppe du formulaire compte aussi.</summary>
    private const int TailleMaxRequete = 2 * 1024 * 1024;

    // ---------- apprenants : le visage d'un apprenant ----------

    [HttpGet("apprenants/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Lecture)]
    [Produces("image/png", "image/jpeg", "image/webp", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult> LireApprenant(Guid id, CancellationToken ct) => LireAsync(SujetPhoto.Apprenant, id, ct);

    [HttpPut("apprenants/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Secretariat)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TailleMaxRequete)]
    [ProducesResponseType<PhotoModifieeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PhotoModifieeDto>> ImporterApprenant(Guid id, IFormFile? fichier, CancellationToken ct) =>
        ImporterAsync(SujetPhoto.Apprenant, id, fichier, ct);

    [HttpDelete("apprenants/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<PhotoModifieeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PhotoModifieeDto>> RetirerApprenant(Guid id, CancellationToken ct) =>
        RetirerAsync(SujetPhoto.Apprenant, id, ct);

    // ---------- personnel : le visage d'un membre du personnel ----------

    [HttpGet("personnel/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Direction)]
    [Produces("image/png", "image/jpeg", "image/webp", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult> LireMembrePersonnel(Guid id, CancellationToken ct) => LireAsync(SujetPhoto.MembrePersonnel, id, ct);

    [HttpPut("personnel/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Direction)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TailleMaxRequete)]
    [ProducesResponseType<PhotoModifieeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PhotoModifieeDto>> ImporterMembrePersonnel(Guid id, IFormFile? fichier, CancellationToken ct) =>
        ImporterAsync(SujetPhoto.MembrePersonnel, id, fichier, ct);

    [HttpDelete("personnel/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<PhotoModifieeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PhotoModifieeDto>> RetirerMembrePersonnel(Guid id, CancellationToken ct) =>
        RetirerAsync(SujetPhoto.MembrePersonnel, id, ct);

    // ---------- examens : le logo d'un examen ----------

    [HttpGet("examens/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Secretariat)]
    [Produces("image/png", "image/jpeg", "image/webp", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult> LireExamen(Guid id, CancellationToken ct) => LireAsync(SujetPhoto.Examen, id, ct);

    [HttpPut("examens/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Direction)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TailleMaxRequete)]
    [ProducesResponseType<PhotoModifieeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PhotoModifieeDto>> ImporterExamen(Guid id, IFormFile? fichier, CancellationToken ct) =>
        ImporterAsync(SujetPhoto.Examen, id, fichier, ct);

    [HttpDelete("examens/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<PhotoModifieeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PhotoModifieeDto>> RetirerExamen(Guid id, CancellationToken ct) =>
        RetirerAsync(SujetPhoto.Examen, id, ct);

    // ---------- documents : la couverture d'un document ----------

    [HttpGet("documents/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Secretariat)]
    [Produces("image/png", "image/jpeg", "image/webp", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult> LireDocument(Guid id, CancellationToken ct) => LireAsync(SujetPhoto.Document, id, ct);

    [HttpPut("documents/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Direction)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(TailleMaxRequete)]
    [ProducesResponseType<PhotoModifieeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PhotoModifieeDto>> ImporterDocument(Guid id, IFormFile? fichier, CancellationToken ct) =>
        ImporterAsync(SujetPhoto.Document, id, fichier, ct);

    [HttpDelete("documents/{id:guid}/photo")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<PhotoModifieeDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public Task<ActionResult<PhotoModifieeDto>> RetirerDocument(Guid id, CancellationToken ct) =>
        RetirerAsync(SujetPhoto.Document, id, ct);

    private async Task<ActionResult> LireAsync(SujetPhoto sujet, Guid id, CancellationToken ct)
    {
        Resultat<PhotoDto> resultat = await obtenir.ExecuterAsync(sujet, id, ct);
        if (!resultat.EstSucces)
        {
            return this.VersProbleme(resultat.Erreur!);
        }

        // Une image privée : le navigateur peut la garder un moment, jamais un cache partagé.
        Response.Headers.CacheControl = "private, max-age=300";
        return File(resultat.Valeur!.Contenu, resultat.Valeur.TypeMime);
    }

    private async Task<ActionResult<PhotoModifieeDto>> ImporterAsync(SujetPhoto sujet, Guid id, IFormFile? fichier, CancellationToken ct)
    {
        if (fichier is null)
        {
            return this.VersProbleme(Erreur.Invalide("Choisissez une image."));
        }

        if (fichier.Length > ReglesImage.TailleMaxOctets)
        {
            return this.VersProbleme(Erreur.Invalide("La photo ne peut pas dépasser 1 Mo."));
        }

        using MemoryStream contenu = new();
        await fichier.CopyToAsync(contenu, ct);
        return Repondre(await definir.ExecuterAsync(sujet, id, contenu.ToArray(), ct));
    }

    private async Task<ActionResult<PhotoModifieeDto>> RetirerAsync(SujetPhoto sujet, Guid id, CancellationToken ct) =>
        Repondre(await retirer.ExecuterAsync(sujet, id, ct));

    private ActionResult<PhotoModifieeDto> Repondre(Resultat<PhotoModifieeDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
