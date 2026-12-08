using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;

namespace Shwo.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    /// <summary>Se connecter : renvoie un jeton à envoyer ensuite dans l'en-tête « Authorization: Bearer … ».</summary>
    /// <response code="200">Identifiants corrects.</response>
    /// <response code="401">E-mail ou mot de passe incorrect.</response>
    [HttpPost("connexion")]
    [AllowAnonymous]
    [ProducesResponseType<Jeton>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Jeton>> Connexion(
        ConnexionCommande commande,
        [FromServices] SeConnecter seConnecter,
        CancellationToken ct)
    {
        Resultat<Jeton> resultat = await seConnecter.ExecuterAsync(commande, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Qui suis-je ? Utile au front pour afficher le nom, le rôle et le site.</summary>
    [HttpGet("moi")]
    [ProducesResponseType<UtilisateurConnecte>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<UtilisateurConnecte> Moi()
    {
        string? site = User.FindFirst("site_id")?.Value;

        return new UtilisateurConnecte(
            Guid.Parse(User.FindFirst("sub")!.Value),
            User.FindFirst("email")!.Value,
            User.FindFirst("role")!.Value,
            site is null ? null : Guid.Parse(site));
    }
}
