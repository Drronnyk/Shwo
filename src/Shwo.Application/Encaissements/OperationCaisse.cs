using Shwo.Domain.Inscriptions;
using Shwo.Domain.Ventes;

namespace Shwo.Application.Encaissements;

/// <summary>
/// De l'argent entré dans la caisse d'un site, quelle que soit sa source : un paiement de cours, un document vendu dans
/// un dossier ou au comptoir. Le tableau de bord et le point de caisse additionnent les mêmes opérations.
/// </summary>
/// <param name="Inscription">Null pour une vente au comptoir.</param>
/// <param name="Vente">Null pour un paiement de cours.</param>
/// <param name="EncaissePar">La personne connectée à ce moment-là. Null pour les plus anciennes opérations.</param>
internal sealed record OperationCaisse(
    Guid SiteId,
    Guid PayeurId,
    DateOnly Le,
    decimal Montant,
    ModePaiement Mode,
    string? Reference,
    long NumeroRecu,
    bool EstAnnulee,
    string? EncaissePar,
    Inscription? Inscription,
    VenteDocument? Vente)
{
    /// <summary>
    /// Toutes les opérations, annulées comprises. Une inscription annulée n'a plus de paiement valide,
    /// mais les documents achetés à part restent encaissés : on la garde donc.
    /// </summary>
    public static List<OperationCaisse> Lister(IEnumerable<Inscription> inscriptions, IEnumerable<VenteComptoir> auComptoir) =>
    [
        .. inscriptions.SelectMany(i => i.Paiements
            .Select(p => new OperationCaisse(
                i.SiteId, i.ApprenantId, p.DatePaiement, p.Montant.Valeur, p.Mode, p.Reference, p.NumeroRecu, p.EstAnnule, p.EncaissePar, i, null))
            .Concat(i.Ventes.Select(v => DeVente(v, i.SiteId, i.ApprenantId, i)))),
        .. auComptoir.Select(v => DeVente(v.Vente, v.SiteId, v.ApprenantId, null)),
    ];

    private static OperationCaisse DeVente(VenteDocument v, Guid siteId, Guid payeurId, Inscription? inscription) => new(
        siteId, payeurId, v.DateVente, v.Montant.Valeur, v.Mode, v.Reference, v.NumeroRecu, v.EstAnnulee, v.EncaissePar, inscription, v);
}
