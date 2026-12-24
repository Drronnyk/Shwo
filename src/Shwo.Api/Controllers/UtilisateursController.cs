using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;

namespace Shwo.Api.Controllers;

/// <summary>Le nouveau rôle et, pour une secrétaire ou un enseignant, le site.</summary>
public sealed record ChangerRoleRequete(string Role, Guid? SiteId);

/// <summary>Le mot de passe provisoire donné par le directeur.</summary>
public sealed record ReinitialisationRequete(string NouveauMotDePasse);

[ApiController]
[Route("api/utilisateurs")]
[Produces("application/json")]
[Authorize(Policy = Politiques.Direction)]
public sealed class UtilisateursController : ControllerBase
{
    /// <summary>Crée le compte d'un membre du personnel (directeur seulement).</summary>
    /// <remarks>Rôles : Directeur, Secretaire, Enseignant. Un secrétaire ou un enseignant doit avoir un site.
    /// Mot de passe : 10 caractères minimum, avec majuscule, minuscule et chiffre.</remarks>
    /// <response code="201">Le compte est créé.</response>
    /// <response code="400">Rôle inconnu, site manquant ou mot de passe trop faible.</response>
    /// <response code="404">Le site n'existe pas.</response>
    /// <response code="409">Un compte existe déjà pour cet e-mail.</response>
    [HttpPost]
    [ProducesResponseType<Guid>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<Guid>> Creer(
        CreerUtilisateurCommande commande,
        [FromServices] CreerUtilisateur creer,
        CancellationToken ct)
    {
        Resultat<Guid> resultat = await creer.ExecuterAsync(commande, ct);

        return resultat.EstSucces
            ? Created($"/api/utilisateurs/{resultat.Valeur}", resultat.Valeur)
            : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Liste tous les comptes du centre, actifs ou non, par e-mail, avec le nom de la personne.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UtilisateurDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<UtilisateurDto>> Lister([FromServices] ListerUtilisateurs lister, CancellationToken ct) =>
        await lister.ExecuterAsync(ct);

    /// <summary>Désactive un compte : plus de connexion, et le jeton en cours est refusé immédiatement.</summary>
    /// <response code="404">Le compte n'existe pas.</response>
    /// <response code="409">On ne peut pas désactiver son propre compte.</response>
    [HttpPost("{id:guid}/desactivation")]
    [ProducesResponseType<CompteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompteDto>> Desactiver(
        Guid id,
        [FromServices] ChangerActivationCompte activation,
        CancellationToken ct) =>
        Repondre(await activation.DesactiverAsync(new ActivationCompteCommande(id, DemandeurId()), ct));

    /// <summary>Réactive un compte désactivé.</summary>
    /// <response code="404">Le compte n'existe pas.</response>
    [HttpPost("{id:guid}/reactivation")]
    [ProducesResponseType<CompteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompteDto>> Reactiver(
        Guid id,
        [FromServices] ChangerActivationCompte activation,
        CancellationToken ct) =>
        Repondre(await activation.ReactiverAsync(new ActivationCompteCommande(id, DemandeurId()), ct));

    /// <summary>Change le rôle et le site d'un compte. La personne doit se reconnecter.</summary>
    /// <response code="400">Rôle inconnu, ou site manquant pour une secrétaire ou un enseignant.</response>
    /// <response code="404">Le compte ou le site n'existe pas.</response>
    /// <response code="409">On ne peut pas changer son propre rôle.</response>
    [HttpPut("{id:guid}/role")]
    [ProducesResponseType<CompteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompteDto>> ChangerRole(
        Guid id,
        ChangerRoleRequete requete,
        [FromServices] ChangerRoleCompte changerRole,
        CancellationToken ct) =>
        Repondre(await changerRole.ExecuterAsync(new ChangerRoleCompteCommande(id, requete.Role, requete.SiteId, DemandeurId()), ct));

    /// <summary>Donne un mot de passe provisoire à une personne qui a oublié le sien, et débloque le compte.</summary>
    /// <response code="400">Le mot de passe est trop faible.</response>
    /// <response code="404">Le compte n'existe pas.</response>
    [HttpPost("{id:guid}/mot-de-passe")]
    [ProducesResponseType<CompteDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompteDto>> Reinitialiser(
        Guid id,
        ReinitialisationRequete requete,
        [FromServices] ReinitialiserMotDePasse reinitialiser,
        CancellationToken ct) =>
        Repondre(await reinitialiser.ExecuterAsync(new ReinitialiserMotDePasseCommande(id, requete.NouveauMotDePasse), ct));

    /// <summary>Le compte du directeur qui fait la demande, lu dans son jeton.</summary>
    private Guid DemandeurId() => Guid.Parse(User.FindFirst("sub")!.Value);

    private ActionResult<CompteDto> Repondre(Resultat<CompteDto> resultat) =>
        resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
}
