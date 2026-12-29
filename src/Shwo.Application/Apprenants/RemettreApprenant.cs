using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Apprenants;

/// <summary>
/// « Remettre dans la liste » : le directeur annule un archivage. La fiche, les inscriptions et les reçus n'avaient pas bougé.
/// </summary>
/// <remarks>
/// L'accès à l'espace apprenant reste fermé : on ne rouvre pas un compte sans que le directeur le demande
/// (Paramètres, Utilisateurs et accès).
/// </remarks>
public sealed class RemettreApprenant(
    IApprenantDepot apprenants,
    LimitesDuForfait limites,
    IUniteDeTravail uniteDeTravail,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<ApprenantDto>> ExecuterAsync(Guid apprenantId, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(apprenantId, ct);
        if (apprenant is null || !apprenant.EstArchive || !perimetre.Autorise(apprenant.SiteId))
        {
            return Erreur.Introuvable("L'apprenant archivé");
        }

        // Il compte de nouveau dans le forfait : sinon, archiver puis remettre contournerait la limite.
        if (!apprenant.EstClient && await limites.RefusAsync(RessourceForfait.Etudiants, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        apprenant.RemettreDansLaListe();
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<ApprenantDto>.Succes(ApprenantDto.Depuis(apprenant));
    }
}
