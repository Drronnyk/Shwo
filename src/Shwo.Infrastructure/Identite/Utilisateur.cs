using Microsoft.AspNetCore.Identity;

namespace Shwo.Infrastructure.Identite;

/// <summary>
/// Un compte du personnel. Ce n'est pas une entité du domaine : c'est un détail technique
/// d'ASP.NET Core Identity (hachage du mot de passe, verrouillage…), d'où sa place ici.
/// </summary>
public sealed class Utilisateur : IdentityUser<Guid>
{
    /// <summary>Le site de rattachement. Null pour le directeur, qui voit tous les sites.</summary>
    public Guid? SiteId { get; set; }
}
