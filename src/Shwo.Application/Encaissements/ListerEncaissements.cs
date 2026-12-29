using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Ventes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Ventes;

namespace Shwo.Application.Encaissements;

/// <param name="SiteId">Le site voulu. Null : tous les sites (directeur). Une secrétaire reçoit toujours le sien.</param>
/// <param name="Texte">Facultatif : le nom, le prénom ou un morceau du téléphone de l'apprenant.</param>
/// <param name="Du">Facultatif : le premier jour de la période, inclus.</param>
/// <param name="Au">Facultatif : le dernier jour de la période, inclus.</param>
/// <param name="ApprenantId">Facultatif : les paiements d'un seul apprenant (l'onglet Paiements de sa fiche).</param>
/// <param name="Page">À partir de 1. Au-delà de la dernière page, on renvoie la dernière.</param>
/// <param name="Taille">15, 25 ou 50. Toute autre valeur donne 15.</param>
public sealed record ListerEncaissementsRequete(
    Guid? SiteId,
    string? Texte = null,
    DateOnly? Du = null,
    DateOnly? Au = null,
    Guid? LangueId = null,
    Niveau? Niveau = null,
    Guid? ApprenantId = null,
    int Page = 1,
    int Taille = 15);

/// <summary>Un encaissement, comme une ligne de caisse : qui a payé, pour quel cours, combien, et ce qui restait dû ensuite.</summary>
/// <param name="NumeroRecu">Le numéro imprimé sur le reçu, par exemple « REC-000042 ».</param>
/// <param name="PaiementId">Le paiement, ou la vente de document : c'est l'identifiant de son reçu.</param>
/// <param name="SoldeApres">
/// Ce qui restait à payer sur l'inscription juste après ce paiement (jamais négatif). Null pour une vente de document :
/// payée comptant, elle ne touche pas à ce que l'apprenant doit pour ses cours.
/// </param>
/// <param name="InscriptionId">Null pour une vente au comptoir, faite sans inscription ; la langue et le niveau aussi.</param>
/// <param name="ApprenantId">Null quand l'acheteur est un client, pas un apprenant.</param>
/// <param name="Document">Pour une vente : le titre du document vendu. Null pour un paiement de cours.</param>
public sealed record LigneEncaissementDto(
    Guid PaiementId,
    Guid? InscriptionId,
    Guid? ApprenantId,
    string Nom,
    string Prenom,
    string Telephone,
    Guid SiteId,
    Guid? LangueId,
    Niveau? Niveau,
    DateOnly DatePaiement,
    decimal Montant,
    ModePaiement Mode,
    string? Reference,
    string NumeroRecu,
    decimal? SoldeApres,
    DateTimeOffset? PhotoModifieeLe,
    string? Document = null,
    int? Quantite = null,
    string? Examen = null);

/// <param name="MontantTotal">La somme de tous les encaissements qui répondent aux filtres, toutes pages confondues.</param>
public sealed record PageEncaissementsDto(
    IReadOnlyList<LigneEncaissementDto> Lignes,
    int Page,
    int Taille,
    int TotalFiltre,
    int NombreDePages,
    decimal MontantTotal);

/// <summary>
/// La liste des encaissements d'un site, du plus récent au plus ancien, page par page, avec recherche et filtres.
/// Les ventes de documents y figurent aussi (sans solde). Les paiements et ventes annulés n'y figurent pas
/// et ne comptent pas dans les soldes.
/// </summary>
/// <remarks>
/// Le solde « après ce paiement » se calcule en rejouant les paiements valides de l'inscription dans l'ordre
/// (date, puis numéro de reçu) : c'est le relevé tel qu'il était au moment du paiement.
/// Comme la liste des apprenants, le calcul se fait en mémoire : un site compte quelques centaines d'inscriptions.
/// </remarks>
public sealed class ListerEncaissements(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    IVenteComptoirDepot ventesComptoir,
    IClientDepot clients,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<PageEncaissementsDto>> ExecuterAsync(ListerEncaissementsRequete requete, CancellationToken ct = default)
    {
        if (requete.Du is { } du && requete.Au is { } au && du > au)
        {
            return Erreur.Invalide("La date de début de la période doit précéder sa date de fin.");
        }

        Guid? siteId = perimetre.SiteImpose ?? requete.SiteId;
        List<Inscription> retenues = (await inscriptions.ListerParSiteAsync(siteId, ct))
            .Where(i => requete.ApprenantId is null || i.ApprenantId == requete.ApprenantId)
            .Where(i => requete.LangueId is null || i.LangueId == requete.LangueId)
            .Where(i => requete.Niveau is null || i.Niveau == requete.Niveau)
            .ToList();

        // Une vente au comptoir ne dépend d'aucun cours : un filtre par langue ou par niveau l'écarte.
        List<VenteComptoir> auComptoir = requete.LangueId is not null || requete.Niveau is not null
            ? []
            : (await ventesComptoir.ListerParSiteAsync(siteId, ct))
                .Where(v => !v.Vente.EstAnnulee)
                .Where(v => requete.ApprenantId is null || v.ApprenantId == requete.ApprenantId)
                .ToList();

        Dictionary<Guid, Apprenant> parId = (await apprenants.ListerParIdsAsync(
                retenues.Select(i => i.ApprenantId).Concat(auComptoir.Select(v => v.ApprenantId).OfType<Guid>()).Distinct().ToList(), ct))
            .ToDictionary(a => a.Id);

        Dictionary<Guid, Client> clientsParId = (await clients.ListerParIdsAsync(
                auComptoir.Select(v => v.ClientId).OfType<Guid>().Distinct().ToList(), ct))
            .ToDictionary(c => c.Id);

        List<LigneEncaissementDto> lignes = retenues
            .Where(i => parId.ContainsKey(i.ApprenantId))
            .SelectMany(i => Releve(i, parId[i.ApprenantId]).Concat(Ventes(i, parId[i.ApprenantId])))
            .Concat(auComptoir.Select(v => AuComptoir(v, v.ApprenantId is Guid id
                ? AcheteurDto.Depuis(parId[id])
                : AcheteurDto.Depuis(clientsParId[v.ClientId!.Value]))))
            .Where(l => requete.Du is null || l.DatePaiement >= requete.Du)
            .Where(l => requete.Au is null || l.DatePaiement <= requete.Au)
            .Where(l => Recherche.Correspond(l.Nom, l.Prenom, l.Telephone, requete.Texte))
            .OrderByDescending(l => l.DatePaiement)
            .ThenByDescending(l => l.NumeroRecu, StringComparer.Ordinal)
            .ToList();

        int taille = Pagination.Taille(requete.Taille);
        int nombreDePages = (int)Math.Ceiling(lignes.Count / (double)taille);
        int page = Math.Clamp(requete.Page, 1, Math.Max(1, nombreDePages));

        return Resultat<PageEncaissementsDto>.Succes(new PageEncaissementsDto(
            lignes.Skip((page - 1) * taille).Take(taille).ToList(),
            page,
            taille,
            lignes.Count,
            nombreDePages,
            lignes.Sum(l => l.Montant)));
    }

    /// <summary>Les paiements valides d'une inscription, chacun avec le solde qui restait juste après lui.</summary>
    private static IEnumerable<LigneEncaissementDto> Releve(Inscription inscription, Apprenant apprenant)
    {
        decimal reste = inscription.TotalDu.Valeur;
        foreach (Paiement paiement in inscription.Paiements
                     .Where(p => !p.EstAnnule)
                     .OrderBy(p => p.DatePaiement)
                     .ThenBy(p => p.NumeroRecu))
        {
            reste -= paiement.Montant.Valeur;
            yield return new LigneEncaissementDto(
                paiement.Id,
                inscription.Id,
                apprenant.Id,
                apprenant.Nom,
                apprenant.Prenom,
                apprenant.Telephone.Valeur,
                inscription.SiteId,
                inscription.LangueId,
                inscription.Niveau,
                paiement.DatePaiement,
                paiement.Montant.Valeur,
                paiement.Mode,
                paiement.Reference,
                ObtenirRecu.FormaterNumero(paiement.NumeroRecu),
                Math.Max(0m, reste),
                apprenant.PhotoModifieeLe,
                Examen: inscription.Examen);
        }
    }

    /// <summary>Les ventes de documents valides d'une inscription : de l'argent encaissé, mais hors des cours.</summary>
    private static IEnumerable<LigneEncaissementDto> Ventes(Inscription inscription, Apprenant apprenant) =>
        inscription.Ventes
            .Where(v => !v.EstAnnulee)
            .Select(v => new LigneEncaissementDto(
                v.Id,
                inscription.Id,
                apprenant.Id,
                apprenant.Nom,
                apprenant.Prenom,
                apprenant.Telephone.Valeur,
                inscription.SiteId,
                inscription.LangueId,
                inscription.Niveau,
                v.DateVente,
                v.Montant.Valeur,
                v.Mode,
                v.Reference,
                ObtenirRecu.FormaterNumero(v.NumeroRecu),
                null,
                apprenant.PhotoModifieeLe,
                v.Titre,
                v.Quantite,
                inscription.Examen));

    /// <summary>Une vente faite sans inscription : son identifiant est celui de la vente au comptoir, qui mène à son reçu.</summary>
    private static LigneEncaissementDto AuComptoir(VenteComptoir vente, AcheteurDto acheteur) => new(
        vente.Id,
        null,
        vente.ApprenantId,
        acheteur.Nom,
        acheteur.Prenom,
        acheteur.Telephone,
        vente.SiteId,
        null,
        null,
        vente.Vente.DateVente,
        vente.Vente.Montant.Valeur,
        vente.Vente.Mode,
        vente.Vente.Reference,
        ObtenirRecu.FormaterNumero(vente.Vente.NumeroRecu),
        null,
        acheteur.PhotoModifieeLe,
        vente.Vente.Titre,
        vente.Vente.Quantite);
}
