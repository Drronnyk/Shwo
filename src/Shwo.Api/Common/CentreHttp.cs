using Shwo.Application.Abstractions;
using Shwo.Infrastructure.Identite;

namespace Shwo.Api.Common;

/// <summary>
/// Lit le centre de langues dans le jeton de la requête en cours (revendication « centre_id »).
/// </summary>
internal sealed class CentreHttp(IHttpContextAccessor accesseur) : ICentreCourant
{
    public Guid? CentreId
    {
        get
        {
            System.Security.Claims.ClaimsPrincipal? utilisateur = accesseur.HttpContext?.User;

            // Personne de connecté (la connexion elle-même, le démarrage de l'API) : pas de centre.
            if (utilisateur?.Identity?.IsAuthenticated != true)
            {
                return null;
            }

            // Un jeton sans centre valide ne voit rien : Guid.Empty ne correspond à aucun centre.
            return Guid.TryParse(utilisateur.FindFirst(GenerateurJeton.RevendicationCentre)?.Value, out Guid centreId)
                ? centreId
                : Guid.Empty;
        }
    }
}
