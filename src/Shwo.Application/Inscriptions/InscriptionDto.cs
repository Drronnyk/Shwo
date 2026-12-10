using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Inscriptions;

public sealed record EcheanceDto(
    TypeEcheance Type,
    int Numero,
    DateOnly DateEcheance,
    decimal MontantDu,
    decimal MontantPaye,
    decimal ResteAPayer,
    bool EstSoldee,
    bool EnRetard);

public sealed record PaiementDto(
    Guid Id,
    string NumeroRecu,
    decimal Montant,
    ModePaiement Mode,
    string? Reference,
    DateOnly DatePaiement,
    bool EstAnnule,
    string? MotifAnnulation);

/// <summary>
/// La fiche d'une inscription : ce qui est dû, ce qui est payé, et la répartition par échéance.
/// </summary>
public sealed record InscriptionDto(
    Guid Id,
    Guid ApprenantId,
    Guid SiteId,
    Guid LangueId,
    Niveau Niveau,
    StatutInscription Statut,
    DateOnly DateDebut,
    DateOnly? DateFin,
    decimal Mensualite,
    int? NombreEcheances,
    DateOnly? ProchaineDateEcheance,
    decimal TotalDu,
    decimal TotalPaye,
    decimal ResteAPayer,
    decimal Avance,
    IReadOnlyList<EcheanceDto> Echeances,
    IReadOnlyList<PaiementDto> Paiements)
{
    /// <param name="aujourdHui">Sert à repérer les échéances en retard (au-delà du délai de grâce).</param>
    public static InscriptionDto Depuis(Inscription inscription, DateOnly aujourdHui)
    {
        HashSet<Guid> enRetard = inscription.Impayes(aujourdHui).Select(s => s.Echeance.Id).ToHashSet();

        return new InscriptionDto(
            inscription.Id,
            inscription.ApprenantId,
            inscription.SiteId,
            inscription.LangueId,
            inscription.Niveau,
            inscription.Statut,
            inscription.DateDebut,
            inscription.DateFin,
            inscription.Mensualite.Valeur,
            inscription.NombreEcheances,
            // Une inscription suspendue, terminée ou dont toutes les mensualités sont générées n'a pas de prochaine échéance.
            inscription.Statut == StatutInscription.Active && !inscription.MensualitesToutesGenerees
                ? inscription.ProchaineDateEcheance
                : null,
            inscription.TotalDu.Valeur,
            inscription.TotalPaye.Valeur,
            inscription.ResteAPayer.Valeur,
            inscription.Avance.Valeur,
            inscription.Situation()
                .Select(s => new EcheanceDto(
                    s.Echeance.Type,
                    s.Echeance.Numero,
                    s.Echeance.DateEcheance,
                    s.Echeance.MontantDu.Valeur,
                    s.MontantPaye.Valeur,
                    s.ResteAPayer.Valeur,
                    s.EstSoldee,
                    enRetard.Contains(s.Echeance.Id)))
                .ToList(),
            inscription.Paiements
                .OrderBy(p => p.DatePaiement)
                .Select(p => new PaiementDto(
                    p.Id, ObtenirRecu.FormaterNumero(p.NumeroRecu), p.Montant.Valeur, p.Mode, p.Reference, p.DatePaiement, p.EstAnnule, p.MotifAnnulation))
                .ToList());
    }
}
