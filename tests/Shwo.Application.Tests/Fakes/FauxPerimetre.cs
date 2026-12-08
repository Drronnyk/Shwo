using Shwo.Application.Abstractions;

namespace Shwo.Application.Tests.Fakes;

/// <param name="SiteImpose">Null : directeur, tous les sites. Sinon : le seul site autorisé.</param>
public sealed record FauxPerimetre(Guid? SiteImpose) : IPerimetreUtilisateur
{
    public static readonly FauxPerimetre Tous = new((Guid?)null);
}
