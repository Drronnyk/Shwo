using Shwo.Application.Abstractions;
using Shwo.Application.Securite;

namespace Shwo.Api.Common;

/// <summary>
/// Lit le périmètre dans le jeton de la requête en cours : le directeur voit tous les sites,
/// les autres seulement celui écrit dans leur jeton (revendication « site_id »).
/// </summary>
internal sealed class PerimetreHttp(IHttpContextAccessor accesseur) : IPerimetreUtilisateur
{
    public Guid? SiteImpose
    {
        get
        {
            System.Security.Claims.ClaimsPrincipal utilisateur = accesseur.HttpContext?.User
                ?? throw new InvalidOperationException("Aucune requête HTTP en cours.");

            if (utilisateur.IsInRole(Roles.Directeur))
            {
                return null;
            }

            // Un compte non directeur sans site valide ne voit rien : Guid.Empty ne correspond à aucun site.
            return Guid.TryParse(utilisateur.FindFirst("site_id")?.Value, out Guid siteId) ? siteId : Guid.Empty;
        }
    }
}
