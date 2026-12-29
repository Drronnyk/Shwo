using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Inscriptions;

/// <summary>
/// US-09 : consulter la situation d'une inscription (échéances, paiements, reste à payer, retards).
/// </summary>
public sealed class ObtenirInscription(
    IInscriptionDepot inscriptions,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<InscriptionDto>> ExecuterAsync(Guid id, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(id, ct);
        // Une inscription d'un autre site, ou d'un autre apprenant pour un apprenant connecté, est traitée comme inexistante.
        if (inscription is null || !perimetre.AutoriseApprenant(inscription.ApprenantId, inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        DateOnly aujourdHui = horloge.AujourdHui();

        return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(
            inscription, aujourdHui, await inscriptions.ListerParApprenantAsync(inscription.ApprenantId, ct)));
    }
}
