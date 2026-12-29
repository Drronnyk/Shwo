using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Abstractions;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Application.Recus;

namespace Shwo.Api.Controllers;

/// <summary>
/// L'onglet Paramètres : le centre de la personne connectée (lu dans son jeton). Tout le personnel le lit,
/// pour l'en-tête des reçus ; seul le directeur le modifie.
/// </summary>
[ApiController]
[Route("api/centre")]
[Produces("application/json")]
public sealed class CentreController : ControllerBase
{
    /// <summary>Le nom, les coordonnées et les mentions du centre, et s'il a un logo.</summary>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<CentreDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CentreDto>> Obtenir([FromServices] ObtenirCentre obtenir, CancellationToken ct) =>
        Repondre(await obtenir.ExecuterAsync(ct));

    /// <summary>Le forfait du centre et ses dates, pour prévenir le directeur avant l'échéance.</summary>
    /// <response code="204">Le centre n'a pas d'abonnement : rien ne lui est fermé.</response>
    [HttpGet("abonnement")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<AbonnementDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<AbonnementDto>> Abonnement([FromServices] ObtenirAbonnement obtenir, CancellationToken ct) =>
        await obtenir.ExecuterAsync(ct) is AbonnementDto abonnement ? Ok(abonnement) : NoContent();

    /// <summary>Où en est le centre pour chaque limite de son forfait. Vide : pas d'abonnement, donc pas de limite.</summary>
    [HttpGet("abonnement/usage")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<IReadOnlyList<UsageForfaitDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UsageForfaitDto>>> Usage([FromServices] LimitesDuForfait limites, CancellationToken ct) =>
        Ok(await limites.UsageAsync(ct));

    /// <summary>Les étapes de mise en route du centre : ce qui est fait et ce qui reste à faire.</summary>
    [HttpGet("demarrage")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<EtapesDeDemarrageDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EtapesDeDemarrageDto>> Demarrage([FromServices] EtapesDeDemarrage etapes, CancellationToken ct) =>
        Ok(await etapes.ExecuterAsync(ct));

    /// <summary>Modifie le nom, les coordonnées et les mentions des reçus. Un champ vide efface l'ancienne valeur.</summary>
    /// <response code="400">Nom vide, téléphone ou e-mail invalide, texte trop long : rien n'est changé.</response>
    [HttpPut]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CentreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CentreDto>> Modifier(
        ModifierCentreCommande commande, [FromServices] ModifierCentre modifier, CancellationToken ct) =>
        Repondre(await modifier.ExecuterAsync(commande, ct));

    /// <summary>Modifie le numéro d'agrément et le numéro de contribuable. Un champ vide efface l'ancienne valeur.</summary>
    /// <response code="400">Numéro de plus de 50 caractères : rien n'est changé.</response>
    [HttpPut("mentions-legales")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CentreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CentreDto>> ModifierMentionsLegales(
        ModifierMentionsLegalesCommande commande, [FromServices] ModifierMentionsLegales modifier, CancellationToken ct) =>
        Repondre(await modifier.ExecuterAsync(commande, ct));

    /// <summary>Modifie le texte proposé à chaque relance. Un texte vide revient à celui de Shwo.</summary>
    /// <response code="400">Texte de plus de 1000 caractères : rien n'est changé.</response>
    [HttpPut("relances/message")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CentreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CentreDto>> ModifierMessageRelance(
        ModifierMessageRelanceCommande commande, [FromServices] ModifierMessageRelance modifier, CancellationToken ct) =>
        Repondre(await modifier.ExecuterAsync(commande, ct));

    /// <summary>Choisit la mise en page des reçus : FactureA4, FactureA5, Classique, Moderne ou Compact.</summary>
    /// <response code="400">Style inconnu : rien n'est changé.</response>
    [HttpPut("recu/style")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CentreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CentreDto>> ChoisirStyleRecu(
        ChoisirStyleRecuCommande commande, [FromServices] ChoisirStyleRecu choisir, CancellationToken ct) =>
        Repondre(await choisir.ExecuterAsync(commande, ct));

    /// <summary>Un reçu d'exemple au nom du centre, en PNG, avec un style et des mentions pas encore enregistrés.</summary>
    /// <response code="400">Style inconnu ou mentions trop longues.</response>
    [HttpPost("recu/apercu")]
    [Authorize(Policy = Politiques.Direction)]
    [Produces("image/png", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> ApercuRecu(ApercuRecuCommande commande, [FromServices] ApercuRecu apercu, CancellationToken ct) =>
        this.VersFichier(await apercu.ExecuterAsync(commande, ct));

    /// <summary>Choisit les moyens de paiement proposés au guichet : la liste envoyée remplace la précédente.</summary>
    /// <response code="400">Liste vide ou moyen inconnu : un centre garde toujours au moins un moyen.</response>
    [HttpPut("modes-paiement")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CentreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CentreDto>> ChoisirModesPaiement(
        ChoisirModesPaiementCommande commande, [FromServices] ChoisirModesPaiement choisir, CancellationToken ct) =>
        Repondre(await choisir.ExecuterAsync(commande, ct));

    /// <summary>L'image du logo, avec son type (PNG, JPEG ou WebP).</summary>
    /// <response code="404">Le centre n'a pas de logo : les reçus portent celui de Shwo.</response>
    [HttpGet("logo")]
    [Authorize(Policy = Politiques.Lecture)]
    [Produces("image/png", "image/jpeg", "image/webp", "application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Logo([FromServices] ObtenirLogoCentre obtenir, CancellationToken ct)
    {
        Resultat<LogoDto> resultat = await obtenir.ExecuterAsync(ct);
        if (!resultat.EstSucces)
        {
            return this.VersProbleme(resultat.Erreur!);
        }

        // Une image privée au centre : le navigateur peut la garder, jamais un cache partagé.
        Response.Headers.CacheControl = "private, max-age=300";
        return File(resultat.Valeur!.Contenu, resultat.Valeur.TypeMime);
    }

    /// <summary>Importe le logo du centre (champ de formulaire « fichier ») : PNG, JPEG ou WebP, 1 Mo au plus.</summary>
    /// <response code="400">Pas de fichier, fichier vide, trop lourd, ou qui n'est pas une image acceptée.</response>
    [HttpPut("logo")]
    [Authorize(Policy = Politiques.Direction)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(2 * 1024 * 1024)]
    [ProducesResponseType<CentreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CentreDto>> ImporterLogo(
        IFormFile? fichier, [FromServices] DefinirLogoCentre definir, CancellationToken ct)
    {
        if (fichier is null)
        {
            return this.VersProbleme(Erreur.Invalide("Choisissez une image pour le logo."));
        }

        if (fichier.Length > Domain.Centres.Logo.TailleMaxOctets)
        {
            return this.VersProbleme(Erreur.Invalide("Le logo ne peut pas dépasser 1 Mo."));
        }

        using MemoryStream contenu = new();
        await fichier.CopyToAsync(contenu, ct);
        return Repondre(await definir.ExecuterAsync(contenu.ToArray(), ct));
    }

    /// <summary>Retire le logo : les reçus reprennent celui de Shwo.</summary>
    [HttpDelete("logo")]
    [Authorize(Policy = Politiques.Direction)]
    [ProducesResponseType<CentreDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CentreDto>> RetirerLogo([FromServices] RetirerLogoCentre retirer, CancellationToken ct) =>
        Repondre(await retirer.ExecuterAsync(ct));

    private ActionResult<CentreDto> Repondre(Resultat<CentreDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
