using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.TableauDeBord;

/// <param name="Annee">L'année du mois voulu. Avec Mois, ou les deux absents pour le mois en cours.</param>
/// <param name="Mois">Le mois voulu, de 1 à 12.</param>
public sealed record TableauDeBordRequete(int? Annee, int? Mois);

/// <summary>La santé financière d'un site.</summary>
/// <param name="Recettes">Les paiements du mois, hors paiements annulés.</param>
/// <param name="NombrePaiements">Le nombre de ces paiements.</param>
/// <param name="Impayes">Ce qui est en retard aujourd'hui (plus de 7 jours après l'échéance), quel que soit le mois demandé.</param>
/// <param name="DossiersEnRetard">Le nombre d'inscriptions qui ont au moins une échéance en retard aujourd'hui.</param>
/// <param name="InscriptionsActives">Les inscriptions actives aujourd'hui.</param>
public sealed record BilanSiteDto(
    Guid SiteId,
    string Nom,
    string Ville,
    decimal Recettes,
    decimal Especes,
    decimal OrangeMoney,
    decimal MtnMobileMoney,
    int NombrePaiements,
    decimal Impayes,
    int DossiersEnRetard,
    int InscriptionsActives);

/// <param name="Date">Le jour du calcul des impayés (aujourd'hui, à Douala).</param>
/// <param name="Recettes">Le total des recettes du mois, tous sites.</param>
/// <param name="Impayes">Le total des impayés du jour, tous sites.</param>
public sealed record TableauDeBordDto(
    int Annee,
    int Mois,
    DateOnly Date,
    decimal Recettes,
    decimal Impayes,
    IReadOnlyList<BilanSiteDto> Sites);

/// <summary>
/// US-11 : le directeur voit les recettes d'un mois et le total des impayés, site par site.
/// </summary>
/// <remarks>
/// Les recettes regardent le mois demandé ; les impayés, eux, sont toujours ceux du jour :
/// une dette d'avril encore due en juin doit apparaître en juin.
/// Réservé au directeur : il voit tous les sites, il n'y a donc pas de périmètre à appliquer.
/// </remarks>
public sealed class ObtenirTableauDeBord(ISiteDepot sites, IInscriptionDepot inscriptions, TimeProvider horloge)
{
    private const int PremiereAnnee = 2000;

    public async Task<Resultat<TableauDeBordDto>> ExecuterAsync(TableauDeBordRequete requete, CancellationToken ct = default)
    {
        DateOnly aujourdHui = horloge.AujourdHui();

        if (requete.Annee is null != requete.Mois is null)
        {
            return Erreur.Invalide("Indiquez l'année et le mois ensemble, ou aucun des deux pour le mois en cours.");
        }

        int annee = requete.Annee ?? aujourdHui.Year;
        int mois = requete.Mois ?? aujourdHui.Month;
        if (mois is < 1 or > 12 || annee < PremiereAnnee || annee > aujourdHui.Year + 1)
        {
            return Erreur.Invalide("Le mois doit aller de 1 à 12, pour une année plausible.");
        }

        DateOnly debutDuMois = new(annee, mois, 1);
        DateOnly finDuMois = debutDuMois.AddMonths(1).AddDays(-1);

        IReadOnlyList<Site> tousLesSites = await sites.ListerAsync(ct);
        ILookup<Guid, Inscription> parSite = (await inscriptions.ListerParSiteAsync(null, ct)).ToLookup(i => i.SiteId);

        List<BilanSiteDto> bilans = tousLesSites
            .OrderBy(s => s.Nom)
            .Select(site => Bilan(site, parSite[site.Id].ToList(), debutDuMois, finDuMois, aujourdHui))
            .ToList();

        return Resultat<TableauDeBordDto>.Succes(new TableauDeBordDto(
            annee,
            mois,
            aujourdHui,
            bilans.Sum(b => b.Recettes),
            bilans.Sum(b => b.Impayes),
            bilans));
    }

    private static BilanSiteDto Bilan(
        Site site,
        IReadOnlyList<Inscription> inscriptions,
        DateOnly debutDuMois,
        DateOnly finDuMois,
        DateOnly aujourdHui)
    {
        List<Paiement> duMois = inscriptions
            .SelectMany(i => i.Paiements)
            .Where(p => !p.EstAnnule && p.DatePaiement >= debutDuMois && p.DatePaiement <= finDuMois)
            .ToList();

        decimal impayes = 0m;
        int dossiersEnRetard = 0;
        foreach (Inscription inscription in inscriptions)
        {
            // Comme pour la liste des impayés : au cas où la tâche de nuit ne serait pas encore passée.
            inscription.GenererEcheancesJusquAu(aujourdHui);
            IReadOnlyList<SituationEcheance> retards = inscription.Impayes(aujourdHui);
            if (retards.Count > 0)
            {
                dossiersEnRetard++;
                impayes += retards.Aggregate(Montant.Zero, (total, r) => total + r.ResteAPayer).Valeur;
            }
        }

        return new BilanSiteDto(
            site.Id,
            site.Nom,
            site.Ville,
            Total(duMois),
            Total(duMois.Where(p => p.Mode == ModePaiement.Especes)),
            Total(duMois.Where(p => p.Mode == ModePaiement.OrangeMoney)),
            Total(duMois.Where(p => p.Mode == ModePaiement.MtnMobileMoney)),
            duMois.Count,
            impayes,
            dossiersEnRetard,
            inscriptions.Count(i => i.Statut == StatutInscription.Active));
    }

    private static decimal Total(IEnumerable<Paiement> paiements) => paiements.Sum(p => p.Montant.Valeur);
}
