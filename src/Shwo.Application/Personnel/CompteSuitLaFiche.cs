using Shwo.Application.Abstractions;
using Shwo.Application.Securite;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Personnel;

/// <summary>
/// La fiche du membre décide, le compte de connexion suit : un enseignant devenu secrétaire se connecte comme
/// secrétaire, un membre désactivé ne se connecte plus. Sans cela, la fiche et le compte divergent en silence.
/// </summary>
/// <remarks>
/// Le compte n'est modifié que s'il diffère de la fiche : chaque changement coupe les sessions ouvertes
/// (nouveau tampon de sécurité), ce qui oblige à se reconnecter avec les bons droits.
/// </remarks>
internal static class CompteSuitLaFiche
{
    /// <summary>Le rôle de connexion qui correspond à un poste.</summary>
    public static string RoleDuCompte(RolePersonnel role) => role switch
    {
        RolePersonnel.Directeur => Roles.Directeur,
        RolePersonnel.Secretaire => Roles.Secretaire,
        _ => Roles.Enseignant,
    };

    /// <summary>Donne au compte du membre, s'il en a un, le rôle et le site de sa fiche.</summary>
    public static async Task AlignerPosteAsync(IServiceIdentite identite, MembrePersonnel membre, CancellationToken ct)
    {
        CompteMembre? compte = await identite.TrouverCompteDuMembreAsync(membre.Id, membre.Email, ct);
        if (compte is null || await identite.TrouverAsync(compte.Id, ct) is not CompteDto actuel)
        {
            return;
        }

        string role = RoleDuCompte(membre.Role);
        if (actuel.Role != role || actuel.SiteId != membre.SiteId)
        {
            await identite.ChangerRoleAsync(compte.Id, role, membre.SiteId, ct);
        }
    }

    /// <summary>Active ou désactive le compte du membre, s'il en a un, comme sa fiche.</summary>
    public static async Task AlignerActivationAsync(IServiceIdentite identite, MembrePersonnel membre, CancellationToken ct)
    {
        CompteMembre? compte = await identite.TrouverCompteDuMembreAsync(membre.Id, membre.Email, ct);
        if (compte is not null && compte.Actif != membre.Actif)
        {
            await identite.DefinirActifAsync(compte.Id, membre.Actif, ct);
        }
    }
}
