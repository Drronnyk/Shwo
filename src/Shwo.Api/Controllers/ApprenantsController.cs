using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;

namespace Shwo.Api.Controllers;

/// <summary>L'e-mail de connexion (facultatif : celui de la fiche par défaut) et un mot de passe provisoire.</summary>
public sealed record CompteApprenantRequete(string? Email, string MotDePasse);

/// <summary>
/// Le contrôleur ne contient aucune règle : il traduit HTTP en appel de cas d'usage, et le résultat en HTTP.
/// </summary>
[ApiController]
[Route("api/apprenants")]
[Produces("application/json")]
public sealed class ApprenantsController : ControllerBase
{
    /// <summary>Enregistre un nouvel apprenant (US-04).</summary>
    /// <response code="201">L'apprenant est créé. telephoneDejaConnu signale un numéro déjà utilisé.</response>
    /// <response code="404">Le site indiqué n'existe pas.</response>
    [HttpPost]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<ApprenantEnregistre>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApprenantEnregistre>> Enregistrer(
        EnregistrerApprenantCommande commande,
        [FromServices] EnregistrerApprenant enregistrerApprenant,
        CancellationToken ct)
    {
        Resultat<ApprenantEnregistre> resultat = await enregistrerApprenant.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(Obtenir), new { id = resultat.Valeur!.ApprenantId }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Ouvre à l'apprenant un accès à son espace, en lecture seule (US-12).</summary>
    /// <remarks>Mot de passe provisoire : 10 caractères minimum, avec majuscule, minuscule et chiffre.
    /// L'apprenant le change ensuite avec POST /api/auth/mot-de-passe.</remarks>
    /// <response code="201">Le compte est créé.</response>
    /// <response code="400">Pas d'e-mail (ni sur la fiche ni dans la demande), ou mot de passe trop faible.</response>
    /// <response code="404">L'apprenant n'existe pas, ou appartient à un autre site.</response>
    /// <response code="409">L'apprenant a déjà un compte, ou l'e-mail est déjà pris.</response>
    [HttpPost("{id:guid}/compte")]
    [Authorize(Policy = Politiques.Secretariat)]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> CreerCompte(
        Guid id,
        CompteApprenantRequete requete,
        [FromServices] CreerCompteApprenant creerCompte,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await creerCompte.ExecuterAsync(new CreerCompteApprenantCommande(id, requete.Email, requete.MotDePasse), ct);

        return resultat.EstSucces
            ? Created($"/api/utilisateurs/{resultat.Valeur}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Renvoie un apprenant par son identifiant.</summary>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<ApprenantDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApprenantDto>> Obtenir(
        Guid id,
        [FromServices] ObtenirApprenant obtenirApprenant,
        CancellationToken ct)
    {
        Resultat<ApprenantDto> resultat = await obtenirApprenant.ExecuterAsync(id, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Les inscriptions de l'apprenant, de la plus récente à la plus ancienne, avec le reste à payer.</summary>
    /// <response code="404">L'apprenant n'existe pas, ou appartient à un autre site.</response>
    [HttpGet("{id:guid}/inscriptions")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<IReadOnlyList<InscriptionResumeDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<InscriptionResumeDto>>> Inscriptions(
        Guid id,
        [FromServices] ListerInscriptionsApprenant listerInscriptions,
        CancellationToken ct)
    {
        Resultat<IReadOnlyList<InscriptionResumeDto>> resultat = await listerInscriptions.ExecuterAsync(id, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>La liste des apprenants d'un site, page par page, avec recherche, filtres et indicateurs.</summary>
    /// <param name="siteId">Le site voulu. Une secrétaire ou un enseignant reçoit toujours le sien.</param>
    /// <param name="q">Facultatif : nom, prénom, téléphone ou e-mail.</param>
    /// <param name="champ">Où chercher q : Tout (par défaut), Nom, Telephone ou Email.</param>
    /// <param name="situation">Facultatif : Inscrit, EnRetard ou SansInscription.</param>
    /// <param name="langueId">Facultatif : seulement les apprenants qui suivent cette langue.</param>
    /// <param name="page">À partir de 1.</param>
    /// <param name="taille">15, 25 ou 50 lignes par page.</param>
    [HttpGet("liste")]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<PageApprenantsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PageApprenantsDto>> Lister(
        [FromQuery] Guid? siteId,
        [FromQuery] string? q,
        [FromQuery] ChampRecherche champ,
        [FromQuery] SituationApprenant? situation,
        [FromQuery] Guid? langueId,
        [FromServices] ListerApprenants listerApprenants,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int taille = 15)
    {
        return Ok(await listerApprenants.ExecuterAsync(
            new ListerApprenantsRequete(siteId, q, champ, situation, langueId, page, taille), ct));
    }

    /// <summary>Recherche par nom, prénom ou téléphone (US-05). Au moins 2 caractères, 20 résultats au plus.</summary>
    /// <param name="q">Le texte tapé au guichet, par exemple « mbarga » ou « 677 12 ».</param>
    /// <param name="siteId">Facultatif : limite la recherche à un site.</param>
    [HttpGet]
    [Authorize(Policy = Politiques.Lecture)]
    [ProducesResponseType<IReadOnlyList<ApprenantDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ApprenantDto>>> Rechercher(
        [FromQuery] string q,
        [FromQuery] Guid? siteId,
        [FromServices] RechercherApprenants rechercherApprenants,
        CancellationToken ct)
    {
        return Ok(await rechercherApprenants.ExecuterAsync(new RechercherApprenantsRequete(q, siteId), ct));
    }
}
