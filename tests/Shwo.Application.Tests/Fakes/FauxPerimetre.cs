using Shwo.Application.Abstractions;

namespace Shwo.Application.Tests.Fakes;

/// <param name="SiteImpose">Null : directeur, tous les sites. Sinon : le seul site autorisé.</param>
/// <param name="ApprenantImpose">Null : le personnel. Sinon : l'apprenant connecté, qui ne voit que ses propres données.</param>
public sealed record FauxPerimetre(Guid? SiteImpose, Guid? ApprenantImpose = null) : IPerimetreUtilisateur
{
    public static readonly FauxPerimetre Tous = new((Guid?)null);
}
