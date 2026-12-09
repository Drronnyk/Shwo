using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Inscriptions;

/// <summary>
/// Ce qui s'imprime ou s'envoie à l'apprenant après un paiement.
/// Le reste à payer et l'avance sont ceux du jour où le reçu est consulté.
/// </summary>
public sealed record RecuDto(
    string Numero,
    DateOnly DatePaiement,
    string Apprenant,
    string Telephone,
    string Site,
    string Langue,
    Niveau Niveau,
    decimal Montant,
    ModePaiement Mode,
    string? Reference,
    bool EstAnnule,
    string? MotifAnnulation,
    decimal ResteAPayer,
    decimal Avance);

/// <summary>
/// US-11 : la secrétaire remet un reçu numéroté à l'apprenant après chaque paiement.
/// </summary>
public sealed class ObtenirRecu(
    IInscriptionDepot inscriptions,
    IApprenantDepot apprenants,
    ISiteDepot sites,
    ILangueDepot langues,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<RecuDto>> ExecuterAsync(Guid inscriptionId, Guid paiementId, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(inscriptionId, ct);
        // Une inscription d'un autre site, ou d'un autre apprenant pour un apprenant connecté, est traitée comme inexistante.
        if (inscription is null || !perimetre.AutoriseApprenant(inscription.ApprenantId, inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        Paiement? paiement = inscription.Paiements.SingleOrDefault(p => p.Id == paiementId);
        if (paiement is null)
        {
            return Erreur.Introuvable("Le paiement");
        }

        // Une inscription existante pointe toujours vers ces trois éléments (clés étrangères) :
        // les « ! » sont donc sûrs ici.
        Apprenant apprenant = (await apprenants.TrouverAsync(inscription.ApprenantId, ct))!;
        Site site = (await sites.TrouverAsync(inscription.SiteId, ct))!;
        Langue langue = (await langues.TrouverAsync(inscription.LangueId, ct))!;

        // Même logique que la consultation : montants à jour, sans écrire en base.
        inscription.GenererEcheancesJusquAu(horloge.AujourdHui());

        return Resultat<RecuDto>.Succes(new RecuDto(
            FormaterNumero(paiement.NumeroRecu),
            paiement.DatePaiement,
            $"{apprenant.Prenom} {apprenant.Nom}",
            apprenant.Telephone.Valeur,
            site.Nom,
            langue.Nom,
            inscription.Niveau,
            paiement.Montant.Valeur,
            paiement.Mode,
            paiement.Reference,
            paiement.EstAnnule,
            paiement.MotifAnnulation,
            inscription.ResteAPayer.Valeur,
            inscription.Avance.Valeur));
    }

    /// <summary>« REC-000042 » : 6 chiffres suffisent pour près d'un million de reçus.</summary>
    public static string FormaterNumero(long numero) => $"REC-{numero:D6}";
}
