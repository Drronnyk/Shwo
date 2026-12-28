using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Shwo.Infrastructure.Identite;

/// <summary>
/// L'adresse d'un compte est valide et ne sert qu'une fois dans son centre. Remplace RequireUniqueEmail d'Identity,
/// qui la refuserait dès qu'un autre centre l'emploie.
/// </summary>
internal sealed class ValidateurEmailParCentre(IdentityErrorDescriber erreurs) : IUserValidator<Utilisateur>
{
    public async Task<IdentityResult> ValidateAsync(UserManager<Utilisateur> manager, Utilisateur user)
    {
        if (string.IsNullOrWhiteSpace(user.Email) || !new EmailAddressAttribute().IsValid(user.Email))
        {
            return IdentityResult.Failed(erreurs.InvalidEmail(user.Email));
        }

        string? normalise = manager.NormalizeEmail(user.Email);
        return await manager.Users.AnyAsync(u => u.CentreId == user.CentreId && u.NormalizedEmail == normalise && u.Id != user.Id)
            ? IdentityResult.Failed(erreurs.DuplicateEmail(user.Email))
            : IdentityResult.Success;
    }
}
