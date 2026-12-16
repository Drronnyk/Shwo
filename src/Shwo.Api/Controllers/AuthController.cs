using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Infrastructure.Identite;

namespace Shwo.Api.Controllers;

/// <summary>Changer son propre mot de passe : l'ancien est exigé.</summary>
public sealed record ChangerMotDePasseRequete(string AncienMotDePasse, string NouveauMotDePasse);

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

    /// <summary>Changer son propre mot de passe (tout compte connecté).</summary>
    /// <remarks>Les autres sessions sont coupées. La réponse contient un nouveau jeton, à utiliser à la place de l'ancien.</remarks>
    /// <response code="200">Le mot de passe est changé ; voici le nouveau jeton.</response>
    /// <response code="400">Ancien mot de passe incorrect, ou nouveau trop faible.</response>
    [HttpPost("mot-de-passe")]
    [ProducesResponseType<Jeton>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Jeton>> ChangerMotDePasse(
        ChangerMotDePasseRequete requete,
        [FromServices] ChangerMonMotDePasse changer,
        CancellationToken ct)
    {
        Resultat<Jeton> resultat = await changer.ExecuterAsync(
            new ChangerMonMotDePasseCommande(Guid.Parse(User.FindFirst("sub")!.Value), requete.AncienMotDePasse, requete.NouveauMotDePasse),
            ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Qui suis-je ? Utile au front pour afficher le nom, le rôle, le site, et l'onglet Centres pour l'administrateur.</summary>
    [HttpGet("moi")]
    [ProducesResponseType<UtilisateurConnecte>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<UtilisateurConnecte> Moi()
    {
        string? site = User.FindFirst("site_id")?.Value;
        string? apprenant = User.FindFirst("apprenant_id")?.Value;
        string? centre = User.FindFirst(GenerateurJeton.RevendicationCentre)?.Value;

        // Le front s'en sert pour afficher, ou non, l'onglet Centres de l'administrateur de la plateforme.
        return new UtilisateurConnecte(
            Guid.Parse(User.FindFirst("sub")!.Value),
            User.FindFirst("email")!.Value,
            User.FindFirst("role")!.Value,
            site is null ? null : Guid.Parse(site),
            apprenant is null ? null : Guid.Parse(apprenant),
            centre is null ? null : Guid.Parse(centre),
            User.HasClaim(GenerateurJeton.RevendicationAdministrateurPlateforme, "true"));
    }
}
