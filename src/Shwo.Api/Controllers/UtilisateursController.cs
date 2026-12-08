using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Api.Common;
using Shwo.Application.Common;
using Shwo.Application.Securite;

namespace Shwo.Api.Controllers;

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
}
