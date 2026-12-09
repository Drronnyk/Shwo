using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;

namespace Shwo.Application.Apprenants;

public sealed class ObtenirApprenant(IApprenantDepot apprenants, IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<ApprenantDto>> ExecuterAsync(Guid id, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(id, ct);

        return apprenant is null || !perimetre.AutoriseApprenant(apprenant.Id, apprenant.SiteId)
            ? Erreur.Introuvable("L'apprenant")
            : Resultat<ApprenantDto>.Succes(ApprenantDto.Depuis(apprenant));
    }
}
