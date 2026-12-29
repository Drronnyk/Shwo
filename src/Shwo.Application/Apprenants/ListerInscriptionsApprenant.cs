using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Apprenants;

/// <summary>
/// Une ligne par inscription sur la fiche d'un apprenant : assez pour choisir le dossier à ouvrir
/// et repérer d'un coup d'œil celui qui a des retards.
/// </summary>
public sealed record InscriptionResumeDto(
    Guid Id,
    Guid LangueId,
    Niveau Niveau,
    StatutInscription Statut,
    DateOnly DateDebut,
    DateOnly? DateFin,
    decimal ResteAPayer,
    int EcheancesEnRetard,
    DateOnly DateFinNiveau,
    decimal TotalDu,
    Niveau? NiveauSuivant,
    bool PretePourNiveauSuivant,
    string? Examen = null,
    bool NiveauFini = false,
    decimal Avance = 0m);

/// <summary>
/// Les inscriptions d'un apprenant, de la plus récente à la plus ancienne.
/// </summary>
public sealed class ListerInscriptionsApprenant(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<IReadOnlyList<InscriptionResumeDto>>> ExecuterAsync(Guid apprenantId, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(apprenantId, ct);
        if (apprenant is null || !perimetre.AutoriseApprenant(apprenant.Id, apprenant.SiteId))
        {
            return Erreur.Introuvable("L'apprenant");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        IReadOnlyList<Inscription> trouvees = await inscriptions.ListerParApprenantAsync(apprenantId, ct);

        IReadOnlyList<InscriptionResumeDto> resumes = trouvees
            .Select(inscription =>
            {
                InscriptionDto fiche = InscriptionDto.Depuis(inscription, aujourdHui, trouvees);
                return new InscriptionResumeDto(
                    fiche.Id,
                    fiche.LangueId,
                    fiche.Niveau,
                    fiche.Statut,
                    fiche.DateDebut,
                    fiche.DateFin,
                    fiche.ResteAPayer,
                    fiche.Echeances.Count(e => e.EnRetard),
                    fiche.DateFinNiveau,
                    fiche.TotalDu,
                    fiche.NiveauSuivant,
                    fiche.PretePourNiveauSuivant,
                    fiche.Examen,
                    fiche.NiveauFini,
                    fiche.Avance);
            })
            .OrderByDescending(r => r.DateDebut)
            .ToList();

        return Resultat<IReadOnlyList<InscriptionResumeDto>>.Succes(resumes);
    }
}
