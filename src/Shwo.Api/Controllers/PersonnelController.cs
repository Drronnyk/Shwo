using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Personnel;
using Shwo.Domain.Personnel;

namespace Shwo.Api.Controllers;

/// <summary>La fiche corrigée. L'Id est dans l'URL ; le poste et le site se changent avec PUT {id}/poste.</summary>
public sealed record ModifierMembrePersonnelRequete(
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    IReadOnlyList<Guid>? LanguesEnseignees,
    DossierPersonnelDto? Dossier);

/// <summary>Le nouveau poste. Le site est ignoré pour un directeur, les langues pour tout autre poste qu'enseignant.</summary>
public sealed record ChangerPosteRequete(RolePersonnel Role, Guid? SiteId, IReadOnlyList<Guid>? LanguesEnseignees);

/// <summary>L'adresse où envoyer l'invitation : celle de la fiche par défaut, corrigée au besoin par le directeur.</summary>
public sealed record InviterMembreRequete(string? Email);

/// <summary>
/// L'onglet Personnel : les fiches des directeurs, secrétaires et enseignants. Réservé au directeur.
/// </summary>
/// <remarks>Une fiche n'est pas un compte de connexion : les comptes restent sous /api/utilisateurs.</remarks>
[ApiController]
[Route("api/personnel")]
[Produces("application/json")]
[Authorize(Policy = Politiques.Direction)]
public sealed class PersonnelController : ControllerBase
{
    /// <summary>Enregistre un membre du personnel. Sa date d'arrivée est l'instant de l'enregistrement.</summary>
    /// <response code="201">Le membre est créé.</response>
    /// <response code="400">Une saisie invalide : téléphone, e-mail, secrétaire sans site, enseignant sans langue…</response>
    /// <response code="404">Le site ou une langue n'existe pas.</response>
    [HttpPost]
    [ProducesResponseType<MembrePersonnelDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MembrePersonnelDto>> Enregistrer(
        EnregistrerMembrePersonnelCommande commande,
        [FromServices] EnregistrerMembrePersonnel enregistrer,
        CancellationToken ct)
    {
        Resultat<MembrePersonnelDto> resultat = await enregistrer.ExecuterAsync(
            commande with { LanguesEnseignees = commande.LanguesEnseignees ?? [] }, ct);

        return resultat.EstSucces
            ? CreatedAtAction(nameof(Obtenir), new { id = resultat.Valeur!.Id }, resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Renvoie la fiche d'un membre du personnel.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<MembrePersonnelDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MembrePersonnelDto>> Obtenir(
        Guid id,
        [FromServices] ObtenirMembrePersonnel obtenir,
        CancellationToken ct)
    {
        Resultat<MembrePersonnelDto> resultat = await obtenir.ExecuterAsync(id, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Corrige l'identité, les coordonnées et, pour un enseignant, ses langues.</summary>
    /// <response code="400">Une saisie invalide.</response>
    /// <response code="404">Le membre ou une langue n'existe pas.</response>
    /// <response code="409">Le membre est désactivé.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<MembrePersonnelDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MembrePersonnelDto>> Modifier(
        Guid id,
        ModifierMembrePersonnelRequete requete,
        [FromServices] ModifierMembrePersonnel modifier,
        CancellationToken ct)
    {
        Resultat<MembrePersonnelDto> resultat = await modifier.ExecuterAsync(
            new ModifierMembrePersonnelCommande(
                id, requete.Nom, requete.Prenom, requete.Telephone, requete.Email, requete.LanguesEnseignees ?? [], requete.Dossier),
            ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Change le poste, le site et les langues : une mutation, une promotion…</summary>
    /// <response code="400">Une secrétaire ou un enseignant sans site, un enseignant sans langue.</response>
    /// <response code="404">Le membre, le site ou une langue n'existe pas.</response>
    /// <response code="409">Le membre est désactivé.</response>
    [HttpPut("{id:guid}/poste")]
    [ProducesResponseType<MembrePersonnelDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MembrePersonnelDto>> ChangerPoste(
        Guid id,
        ChangerPosteRequete requete,
        [FromServices] ChangerPosteMembrePersonnel changerPoste,
        CancellationToken ct)
    {
        Resultat<MembrePersonnelDto> resultat = await changerPoste.ExecuterAsync(
            new ChangerPosteMembrePersonnelCommande(id, requete.Role, requete.SiteId, requete.LanguesEnseignees ?? []), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Désactive un membre qui a quitté le centre. Sa fiche reste, son nom reste lisible dans l'historique.</summary>
    /// <response code="409">Il est déjà désactivé.</response>
    [HttpPost("{id:guid}/desactivation")]
    [ProducesResponseType<MembrePersonnelDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<MembrePersonnelDto>> Desactiver(
        Guid id,
        [FromServices] ChangerActivationMembrePersonnel changerActivation,
        CancellationToken ct) => ChangerActivationAsync(id, actif: false, changerActivation, ct);

    /// <summary>Réactive un membre désactivé.</summary>
    /// <response code="409">Il est déjà actif.</response>
    [HttpPost("{id:guid}/reactivation")]
    [ProducesResponseType<MembrePersonnelDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<MembrePersonnelDto>> Reactiver(
        Guid id,
        [FromServices] ChangerActivationMembrePersonnel changerActivation,
        CancellationToken ct) => ChangerActivationAsync(id, actif: true, changerActivation, ct);

    /// <summary>Le personnel d'un site et les directeurs, page par page, avec recherche, filtres et indicateurs.</summary>
    /// <param name="siteId">Le site affiché en haut. Absent : tout le personnel.</param>
    /// <param name="q">Facultatif : nom, prénom, téléphone ou e-mail.</param>
    /// <param name="role">Facultatif : Directeur, Secretaire ou Enseignant.</param>
    /// <param name="statut">Facultatif : Actif ou Desactive.</param>
    /// <param name="page">À partir de 1.</param>
    /// <param name="taille">15, 25 ou 50 lignes par page.</param>
    [HttpGet("liste")]
    [ProducesResponseType<PagePersonnelDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagePersonnelDto>> Lister(
        [FromQuery] Guid? siteId,
        [FromQuery] string? q,
        [FromQuery] RolePersonnel? role,
        [FromQuery] StatutMembre? statut,
        [FromServices] ListerPersonnel lister,
        CancellationToken ct,
        [FromQuery] int page = 1,
        [FromQuery] int taille = 15)
    {
        return Ok(await lister.ExecuterAsync(new ListerPersonnelRequete(siteId, q, role, statut, page, taille), ct));
    }

    /// <summary>L'onglet Compte : le statut du compte de connexion du membre, et l'adresse à proposer pour l'invitation.</summary>
    [HttpGet("{id:guid}/compte")]
    [ProducesResponseType<CompteMembreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompteMembreDto>> Compte(
        Guid id,
        [FromServices] ObtenirCompteMembre obtenir,
        CancellationToken ct)
    {
        Resultat<CompteMembreDto> resultat = await obtenir.ExecuterAsync(id, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>
    /// Envoie (ou renvoie) au membre une invitation à créer son mot de passe. Le compte est créé à ce moment,
    /// sans mot de passe ; l'adresse saisie devient celle de la fiche.
    /// </summary>
    /// <response code="200">Invitation préparée. EmailEnvoye faux : l'e-mail n'est pas parti, à renvoyer.</response>
    /// <response code="400">Adresse absente ou invalide.</response>
    /// <response code="404">Le membre n'existe pas.</response>
    /// <response code="409">Adresse déjà utilisée, membre désactivé, ou compte déjà actif.</response>
    [HttpPost("{id:guid}/invitation")]
    [ProducesResponseType<CompteMembreDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompteMembreDto>> Inviter(
        Guid id,
        InviterMembreRequete requete,
        [FromServices] InviterMembrePersonnel inviter,
        CancellationToken ct)
    {
        Resultat<CompteMembreDto> resultat = await inviter.ExecuterAsync(new InviterMembrePersonnelCommande(id, requete.Email), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    private async Task<ActionResult<MembrePersonnelDto>> ChangerActivationAsync(
        Guid id,
        bool actif,
        ChangerActivationMembrePersonnel changerActivation,
        CancellationToken ct)
    {
        Resultat<MembrePersonnelDto> resultat = await changerActivation.ExecuterAsync(id, actif, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }
}
