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

/// <summary>Un document vendu à l'apprenant : payé comptant, avec son propre reçu.</summary>
public sealed record VenteDocumentDto(
    Guid Id,
    string NumeroRecu,
    Guid DocumentId,
    string Titre,
    int Quantite,
    decimal PrixUnitaire,
    decimal Montant,
    ModePaiement Mode,
    string? Reference,
    DateOnly DateVente,
    bool EstAnnulee,
    string? MotifAnnulation);

/// <summary>Un livre compris dans les frais de l'inscription.</summary>
/// <param name="RemisLe">Null : il reste à remettre.</param>
public sealed record LivreComprisDto(Guid Id, Guid DocumentId, string Titre, DateOnly? RemisLe);

/// <summary>
/// La fiche d'une inscription : ce qui est dû, ce qui est payé, et la répartition par échéance.
/// </summary>
/// <param name="SessionId">Null pour une inscription d'avant les sessions.</param>
/// <param name="Examen">Pour une préparation : le nom de l'examen. Null pour un cours.</param>
/// <param name="TotalPaye">Ce qui règle ce cours, avance reçue comprise et avance reportée déduite.</param>
/// <param name="AvanceRecue">L'avance venue du niveau d'avant : déjà dans TotalPaye, mais jamais dans la caisse une seconde fois.</param>
/// <param name="AvanceReportee">L'avance partie vers le niveau suivant.</param>
/// <param name="NiveauFini">La date de fin est passée, et le dossier n'est ni terminé ni passé au niveau suivant.</param>
/// <param name="MotifAnnulation">Null tant que l'inscription n'est pas annulée.</param>
public sealed record InscriptionDto(
    Guid Id,
    Guid ApprenantId,
    Guid SiteId,
    Guid LangueId,
    Niveau Niveau,
    StatutInscription Statut,
    DateOnly DateDebut,
    DateOnly? DateFin,
    decimal Prix,
    decimal FraisInscription,
    DateOnly DateFinNiveau,
    decimal TotalDu,
    decimal TotalPaye,
    decimal ResteAPayer,
    decimal Avance,
    IReadOnlyList<EcheanceDto> Echeances,
    IReadOnlyList<PaiementDto> Paiements,
    IReadOnlyList<VenteDocumentDto> Ventes,
    IReadOnlyList<LivreComprisDto> LivresCompris,
    Niveau? NiveauSuivant = null,
    bool PretePourNiveauSuivant = false,
    Guid? SessionId = null,
    string? Examen = null,
    string? MotifAnnulation = null,
    bool NiveauFini = false,
    decimal AvanceRecue = 0m,
    decimal AvanceReportee = 0m)
{
    /// <param name="aujourdHui">Sert à repérer les échéances en retard (au-delà du délai de grâce).</param>
    /// <param name="deLApprenant">Ses autres inscriptions : s'il a déjà continué, le niveau suivant n'est plus proposé.</param>
    public static InscriptionDto Depuis(Inscription inscription, DateOnly aujourdHui, IEnumerable<Inscription>? deLApprenant = null)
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
            inscription.Prix.Valeur,
            inscription.FraisInscription.Valeur,
            inscription.DateFinNiveau,
            inscription.TotalDu.Valeur,
            inscription.TotalRegle.Valeur,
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
                .ToList(),
            inscription.Ventes
                .OrderBy(v => v.DateVente)
                .ThenBy(v => v.NumeroRecu)
                .Select(v => new VenteDocumentDto(
                    v.Id, ObtenirRecu.FormaterNumero(v.NumeroRecu), v.DocumentId, v.Titre, v.Quantite, v.PrixUnitaire.Valeur,
                    v.Montant.Valeur, v.Mode, v.Reference, v.DateVente, v.EstAnnulee, v.MotifAnnulation))
                .ToList(),
            inscription.LivresCompris
                .OrderBy(l => l.Titre, StringComparer.CurrentCultureIgnoreCase)
                .Select(l => new LivreComprisDto(l.Id, l.DocumentId, l.Titre, l.RemisLe))
                .ToList(),
            inscription.Examen is null ? inscription.Niveau.Suivant() : null,
            inscription.EstPretePourLeNiveauSuivant(aujourdHui) && !PasserAuNiveauSuivant.DejaSuivi(inscription, deLApprenant ?? []),
            inscription.SessionId,
            inscription.Examen,
            inscription.MotifAnnulation,
            inscription.NiveauFini(aujourdHui),
            inscription.AvanceRecue.Valeur,
            inscription.AvanceReportee.Valeur);
    }
}
