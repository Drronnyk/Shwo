using Shwo.Application.Abstractions;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Inscriptions;

/// <summary>Un document réglé en même temps que le cours : une ligne de plus sur la même facture.</summary>
public sealed record VenteJointeDto(string Numero, string Document, int Quantite, decimal PrixUnitaire, decimal Montant);

/// <summary>
/// Ce qui s'imprime ou s'envoie à l'apprenant après un paiement.
/// Le reste à payer et l'avance sont ceux du jour où le reçu est consulté.
/// </summary>
/// <param name="Centre">L'en-tête du reçu : nom, coordonnées, mentions et logo du centre.</param>
/// <param name="LivresCompris">Les titres des livres compris dans les frais : rappelés sur la première facture, sans changer le total.</param>
/// <param name="Montant">Le paiement du cours seul ; <see cref="Total"/> y ajoute les documents réglés en même temps.</param>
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
    decimal Avance,
    CentreDto? Centre = null,
    string? Examen = null,
    IReadOnlyList<VenteJointeDto>? Ventes = null,
    IReadOnlyList<string>? LivresCompris = null)
{
    public decimal Total => Montant + (Ventes?.Sum(v => v.Montant) ?? 0m);
}

/// <summary>
/// US-11 : la secrétaire remet un reçu numéroté à l'apprenant après chaque paiement.
/// </summary>
public sealed class ObtenirRecu(
    IInscriptionDepot inscriptions,
    IApprenantDepot apprenants,
    ISiteDepot sites,
    ILangueDepot langues,
    IPerimetreUtilisateur perimetre,
    ICentreDepot centres,
    ICentreCourant centreCourant)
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
        Domain.Centres.Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, centreCourant, ct);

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
            inscription.Avance.Valeur,
            centre is null ? null : CentreDto.Depuis(centre),
            inscription.Examen,
            [.. inscription.VentesRegleesAvec(paiement).Select(v => new VenteJointeDto(
                FormaterNumero(v.NumeroRecu), v.Titre, v.Quantite, v.PrixUnitaire.Valeur, v.Montant.Valeur))],
            [.. inscription.LivresComprisSur(paiement).Select(l => l.Titre)]));
    }

    /// <summary>« REC-000042 » : 6 chiffres suffisent pour près d'un million de reçus.</summary>
    public static string FormaterNumero(long numero) => $"REC-{numero:D6}";
}
