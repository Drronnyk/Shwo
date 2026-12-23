using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shwo.Domain.Common;

namespace Shwo.Api.Common;

/// <summary>
/// Transforme les exceptions lancées par le domaine en réponses HTTP lisibles :
/// <list type="bullet">
/// <item>ArgumentException (saisie invalide, ex. téléphone « 123 ») → 400 Bad Request ;</item>
/// <item>InvalidOperationException (action interdite dans l'état actuel, ex. suspendre une
/// inscription terminée) → 409 Conflict ;</item>
/// <item>DbUpdateConcurrencyException (deux guichets ont modifié la même ligne en même temps, ex. un stock) → 409 Conflict.</item>
/// </list>
/// Seules les exceptions nées dans Shwo.Domain sont traduites : leurs messages sont écrits pour
/// l'utilisateur. Toute autre exception reste une erreur 500, sans détail technique exposé.
/// </summary>
public sealed class GestionnaireErreursDomaine(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        if (exception is not DbUpdateConcurrencyException && !VientDuDomaine(exception))
        {
            return false;
        }

        (int statut, string titre) = exception switch
        {
            DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "modification-simultanee"),
            ArgumentException => (StatusCodes.Status400BadRequest, "saisie-invalide"),
            InvalidOperationException => (StatusCodes.Status409Conflict, "operation-impossible"),
            _ => (0, string.Empty),
        };

        if (statut == 0)
        {
            return false;
        }

        http.Response.StatusCode = statut;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = statut,
                Title = titre,
                Detail = MessageSansNomDeParametre(exception),
            },
        });
    }

    private static bool VientDuDomaine(Exception exception) =>
        exception.TargetSite?.DeclaringType?.Assembly == typeof(Entite).Assembly;

    /// <summary>ArgumentException ajoute « (Parameter 'saisie') » au message : inutile pour l'utilisateur.</summary>
    private static string MessageSansNomDeParametre(Exception exception) =>
        exception is DbUpdateConcurrencyException
            ? "Quelqu'un vient de modifier ces données en même temps que vous : actualisez la page, puis réessayez."
            : exception is ArgumentException { ParamName: not null } argument
            ? argument.Message.Replace($" (Parameter '{argument.ParamName}')", string.Empty, StringComparison.Ordinal)
            : exception.Message;
}
