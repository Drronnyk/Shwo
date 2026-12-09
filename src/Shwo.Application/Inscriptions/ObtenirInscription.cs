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

        // On calcule les mensualités échues pour afficher un montant juste, mais on ne sauvegarde pas :
        // une lecture ne modifie jamais la base. L'enregistrement est fait par les opérations d'écriture
        // (paiement, changement de statut) et par la tâche quotidienne (GenererMensualites).
        inscription.GenererEcheancesJusquAu(aujourdHui);

        return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(inscription, aujourdHui));
    }
}
