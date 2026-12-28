using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Infrastructure.Identite;

namespace Shwo.Api.Common;

/// <summary>À poser sur ce qui reste ouvert quand le centre n'a plus accès à Shwo : savoir qui l'on est, lire sa facture.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SansAbonnementAttribute : Attribute;

/// <summary>
/// À poser sur une route qui ne révèle rien et qu'un écran appelle sans arrêt : la signature du jeton suffit,
/// le compte n'est pas relu en base.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class SansLectureDuCompteAttribute : Attribute;

/// <summary>
/// Refuse toute requête d'un centre bloqué ou dont l'abonnement est terminé, avec le code 402 (Payment Required) : l'écran affiche
/// alors son cadenas. Le contrôle est ici, avant tous les contrôleurs, et non dans chacun : une nouvelle route est
/// fermée d'office.
/// </summary>
/// <remarks>
/// L'administrateur de la plateforme passe toujours, même si son propre centre est à échéance :
/// sinon plus personne ne pourrait renouveler un abonnement.
/// </remarks>
internal sealed class AbonnementRequis(RequestDelegate suite)
{
    public async Task InvokeAsync(HttpContext http, VerifierAbonnement verifier, IProblemDetailsService problemes)
    {
        if (EstConcernee(http) && await verifier.ExecuterAsync(http.RequestAborted) is Erreur erreur)
        {
            http.Response.StatusCode = StatusCodes.Status402PaymentRequired;
            await problemes.WriteAsync(new ProblemDetailsContext
            {
                HttpContext = http,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status402PaymentRequired, Title = erreur.Code, Detail = erreur.Message,
                },
            });
            return;
        }

        await suite(http);
    }

    private static bool EstConcernee(HttpContext http)
    {
        EndpointMetadataCollection? route = http.GetEndpoint()?.Metadata;
        return route is not null
            && route.GetMetadata<IAllowAnonymous>() is null
            && route.GetMetadata<SansAbonnementAttribute>() is null
            && http.User.Identity?.IsAuthenticated == true
            && !http.User.HasClaim(GenerateurJeton.RevendicationAdministrateurPlateforme, "true");
    }
}
