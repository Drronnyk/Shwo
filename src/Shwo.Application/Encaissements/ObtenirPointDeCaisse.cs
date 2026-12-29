using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Encaissements;

/// <param name="SiteId">Le site voulu. Null : tous les sites (directeur). Une secrétaire reçoit toujours le sien.</param>
/// <param name="Date">Null : aujourd'hui, à Douala.</param>
public sealed record PointDeCaisseRequete(Guid? SiteId, DateOnly? Date = null);

/// <summary>Ce qu'il doit y avoir en caisse, mode par mode.</summary>
public sealed record TotauxCaisseDto(
    decimal Total, decimal Especes, decimal OrangeMoney, decimal MtnMobileMoney, decimal VirementBancaire, int Operations)
{
    internal static TotauxCaisseDto De(IReadOnlyCollection<OperationCaisse> operations)
    {
        decimal Par(ModePaiement mode) => operations.Where(o => o.Mode == mode).Sum(o => o.Montant);
        return new TotauxCaisseDto(
            operations.Sum(o => o.Montant),
            Par(ModePaiement.Especes),
            Par(ModePaiement.OrangeMoney),
            Par(ModePaiement.MtnMobileMoney),
            Par(ModePaiement.VirementBancaire),
            operations.Count);
    }
}

/// <param name="Nom">Qui a encaissé. Null : une opération d'avant que Shwo ne le retienne.</param>
public sealed record CaisseParPersonneDto(string? Nom, TotauxCaisseDto Totaux);

/// <summary>Une opération du jour, telle qu'on la pointe avec les reçus.</summary>
/// <param name="LangueId">Null pour une vente au comptoir ; le niveau aussi.</param>
/// <param name="Document">Pour une vente : le titre du document.</param>
public sealed record LigneCaisseDto(
    string NumeroRecu,
    string Payeur,
    Guid? LangueId,
    Niveau? Niveau,
    string? Examen,
    string? Document,
    int? Quantite,
    decimal Montant,
    ModePaiement Mode,
    string? Reference,
    string? EncaissePar,
    bool EstAnnulee);

/// <param name="ParPersonne">Celle qui a le plus encaissé en tête.</param>
/// <param name="Lignes">Dans l'ordre des reçus, annulées comprises : elles ne comptent dans aucun total.</param>
public sealed record PointDeCaisseDto(
    DateOnly Date,
    Guid? SiteId,
    TotauxCaisseDto Totaux,
    IReadOnlyList<CaisseParPersonneDto> ParPersonne,
    IReadOnlyList<LigneCaisseDto> Lignes);

/// <summary>
/// Le point de caisse d'un jour : ce que chaque personne a encaissé, mode par mode, pour comparer avec le tiroir
/// et les comptes Mobile Money avant de fermer.
/// </summary>
public sealed class ObtenirPointDeCaisse(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    IVenteComptoirDepot ventesComptoir,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<PointDeCaisseDto> ExecuterAsync(PointDeCaisseRequete requete, CancellationToken ct = default)
    {
        Guid? siteId = perimetre.SiteImpose ?? requete.SiteId;
        DateOnly date = requete.Date ?? horloge.AujourdHui();

        List<OperationCaisse> duJour = OperationCaisse
            .Lister(await inscriptions.ListerParSiteAsync(siteId, ct), await ventesComptoir.ListerParSiteAsync(siteId, ct))
            .Where(o => o.Le == date)
            .OrderBy(o => o.NumeroRecu)
            .ToList();
        List<OperationCaisse> valides = duJour.Where(o => !o.EstAnnulee).ToList();

        Dictionary<Guid, Apprenant> payeurs = (await apprenants.ListerParIdsAsync(duJour.Select(o => o.PayeurId).Distinct().ToList(), ct))
            .ToDictionary(a => a.Id);

        return new PointDeCaisseDto(
            date,
            siteId,
            TotauxCaisseDto.De(valides),
            valides
                .GroupBy(o => o.EncaissePar)
                .Select(g => new CaisseParPersonneDto(g.Key, TotauxCaisseDto.De(g.ToList())))
                .OrderByDescending(p => p.Totaux.Total)
                .ToList(),
            duJour
                .Select(o => new LigneCaisseDto(
                    ObtenirRecu.FormaterNumero(o.NumeroRecu),
                    payeurs.TryGetValue(o.PayeurId, out Apprenant? a) ? $"{a.Prenom} {a.Nom}" : string.Empty,
                    o.Inscription?.LangueId,
                    o.Inscription?.Niveau,
                    o.Inscription?.Examen,
                    o.Vente?.Titre,
                    o.Vente?.Quantite,
                    o.Montant,
                    o.Mode,
                    o.Reference,
                    o.EncaissePar,
                    o.EstAnnulee))
                .ToList());
    }
}
