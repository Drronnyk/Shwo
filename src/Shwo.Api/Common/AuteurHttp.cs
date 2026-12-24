using Shwo.Application.Abstractions;

namespace Shwo.Api.Common;

/// <summary>La personne connectée, lue dans son jeton, pour le journal d'activité.</summary>
internal sealed class AuteurHttp(IHttpContextAccessor accesseur) : IAuteurCourant
{
    public Guid? Id => Guid.TryParse(accesseur.HttpContext?.User.FindFirst("sub")?.Value, out Guid id) ? id : null;

    public string? Email => accesseur.HttpContext?.User.FindFirst("email")?.Value;
}
