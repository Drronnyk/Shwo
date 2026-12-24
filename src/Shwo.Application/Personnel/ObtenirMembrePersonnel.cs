using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Personnel;

/// <summary>« Voir » dans le menu de la liste : la fiche d'un membre du personnel.</summary>
public sealed class ObtenirMembrePersonnel(IMembrePersonnelDepot membres)
{
    public async Task<Resultat<MembrePersonnelDto>> ExecuterAsync(Guid id, CancellationToken ct = default)
    {
        MembrePersonnel? membre = await membres.TrouverAsync(id, ct);

        return membre is null
            ? Erreur.Introuvable("Le membre du personnel")
            : Resultat<MembrePersonnelDto>.Succes(
                MembrePersonnelDto.Depuis(membre) with { Dossier = DossierPersonnelDto.Depuis(membre) });
    }
}
