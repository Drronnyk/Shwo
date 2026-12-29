using Microsoft.AspNetCore.Mvc;
using Shwo.Application.Common;

namespace Shwo.Api.Common;

/// <summary>
/// Traduit une Erreur de l'Application en réponse HTTP au format standard ProblemDetails (RFC 9457).
/// C'est le seul endroit qui connaît à la fois les codes d'erreur métier et les codes HTTP.
/// </summary>
public static class ResultatExtensions
{
    public static ActionResult VersProbleme(this ControllerBase controleur, Erreur erreur)
    {
        int statut = erreur.Code switch
        {
            "introuvable" => StatusCodes.Status404NotFound,
            "conflit" or "reference-partagee" => StatusCodes.Status409Conflict,
            "non-autorise" => StatusCodes.Status401Unauthorized,
            "interdit" => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status400BadRequest,
        };

        return controleur.Problem(detail: erreur.Message, statusCode: statut, title: erreur.Code);
    }
}
