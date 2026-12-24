using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;

namespace Shwo.Application.Apprenants;

public sealed class ObtenirApprenant(IApprenantDepot apprenants, IPerimetreUtilisateur perimetre)
{
    /// <param name="avecPiece">Vrai si le lecteur a le droit de voir la pièce d'identité.</param>
    public async Task<Resultat<ApprenantDto>> ExecuterAsync(Guid id, bool avecPiece = false, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(id, ct);

        return apprenant is null || !perimetre.AutoriseApprenant(apprenant.Id, apprenant.SiteId)
            ? Erreur.Introuvable("L'apprenant")
            : Resultat<ApprenantDto>.Succes(ApprenantDto.Depuis(apprenant, avecPiece));
    }
}
