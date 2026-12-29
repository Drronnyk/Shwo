using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Encaissements;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.TableauDeBord;

/// <summary>La durée que regarde le tableau de bord, toujours alignée sur le calendrier.</summary>
public enum PeriodeTableau
{
    Mois,
    Trimestre,
    Annee,
}

/// <param name="SiteId">Le site voulu. Null : tous les sites additionnés (directeur seulement).</param>
/// <param name="Periode">Le mois, le trimestre ou l'année qui contient Date.</param>
/// <param name="Date">Un jour de la période voulue. Null : aujourd'hui, à Douala.</param>
public sealed record TableauDeBordRequete(Guid? SiteId, PeriodeTableau Periode = PeriodeTableau.Mois, DateOnly? Date = null);

/// <summary>L'argent encaissé sur la période, hors paiements annulés.</summary>
/// <param name="RecettesPeriodePrecedente">La même chose sur la période d'avant, de même durée : pour dire « +12 % ».</param>
public sealed record FinancesDto(
    decimal Recettes,
    decimal RecettesPeriodePrecedente,
    int NombrePaiements,
    decimal Especes,
    decimal OrangeMoney,
    decimal MtnMobileMoney,
    decimal VirementBancaire,
    decimal Cours,
    decimal Documents);

/// <summary>Ce qui est en retard aujourd'hui, quelle que soit la période : une dette d'avril encore due en juin compte en juin.</summary>
/// <param name="Frais">La part due au titre des frais d'inscription.</param>
/// <param name="Cours">La part due au titre des cours : solde du niveau (ou mensualités d'avant le prix par niveau).</param>
public sealed record ImpayesTableauDto(decimal Montant, int Dossiers, decimal Frais, decimal Cours);

/// <param name="NouvellesInscriptions">Les inscriptions dont le cours commence dans la période.</param>
/// <param name="Actives">Les cours suivis aujourd'hui : actifs, et pas encore finis.</param>
/// <param name="NiveauFini">Celles dont le niveau est fini, mais ni terminées ni passées au niveau suivant.</param>
/// <param name="Suspendues">Les inscriptions suspendues aujourd'hui.</param>
/// <param name="TermineesSurLaPeriode">Les inscriptions arrêtées pendant la période.</param>
/// <param name="FinissentBientot">Les inscriptions actives dont le niveau finit dans les 14 jours : à réinscrire au niveau suivant.</param>
/// <param name="ApprenantsActifs">Les apprenants qui suivent au moins un cours aujourd'hui (une personne inscrite à deux langues compte une fois).</param>
public sealed record EffectifsDto(
    int NouvellesInscriptions,
    int NouvellesPeriodePrecedente,
    int Actives,
    int Suspendues,
    int TermineesSurLaPeriode,
    int FinissentBientot,
    int ApprenantsActifs,
    int NiveauFini);

/// <summary>Un point des courbes : un mois.</summary>
public sealed record MoisDto(int Annee, int Mois, decimal Recettes, int NouvellesInscriptions);

/// <summary>Les inscriptions actives d'une langue ; le nom et la couleur viennent du référentiel, côté écran.</summary>
public sealed record LangueEffectifDto(Guid LangueId, int Actives);

/// <summary>Un site, comparé aux autres sur la même période.</summary>
public sealed record SiteBilanDto(
    Guid SiteId,
    string Nom,
    int ApprenantsActifs,
    int InscriptionsActives,
    decimal Recettes,
    decimal Impayes);

/// <param name="Date">Aujourd'hui, à Douala : le jour du calcul des impayés et des statuts.</param>
/// <param name="SiteId">Le site regardé ; null si tous les sites sont additionnés.</param>
/// <param name="Evolution">Les douze mois qui finissent avec la période, du plus ancien au plus récent.</param>
/// <param name="ParLangue">Les langues suivies, de la plus demandée à la moins demandée.</param>
/// <param name="ParSite">La comparaison des sites, triés par nom ; null pour une secrétaire, qui ne voit que le sien.</param>
public sealed record TableauDeBordDto(
    DateOnly Date,
    Guid? SiteId,
    PeriodeTableau Periode,
    DateOnly Debut,
    DateOnly Fin,
    FinancesDto Finances,
    ImpayesTableauDto Impayes,
    EffectifsDto Effectifs,
    IReadOnlyList<MoisDto> Evolution,
    IReadOnlyList<LangueEffectifDto> ParLangue,
    IReadOnlyList<SiteBilanDto>? ParSite);

/// <summary>
/// Le tableau de bord d'un site sur un mois, un trimestre ou une année : recettes et modes de paiement,
/// impayés du jour, inscriptions, langues suivies, et pour le directeur la comparaison des sites.
/// </summary>
/// <remarks>
/// Une secrétaire voit toujours son site, quel que soit le site demandé (comme pour les impayés).
/// Les calculs se font en mémoire, comme pour les impayés : un site compte quelques centaines d'inscriptions.
/// </remarks>
public sealed class ObtenirTableauDeBord(
    ISiteDepot sites,
    IInscriptionDepot inscriptions,
    IVenteComptoirDepot ventesComptoir,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    private const int PremiereAnnee = 2000;

    /// <summary>Un niveau qui finit dans ce délai est signalé : c'est le moment de proposer le niveau suivant.</summary>
    private const int JoursAvantFinDeNiveau = 14;

    public async Task<Resultat<TableauDeBordDto>> ExecuterAsync(TableauDeBordRequete requete, CancellationToken ct = default)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        DateOnly date = requete.Date ?? aujourdHui;
        if (date.Year < PremiereAnnee || date.Year > aujourdHui.Year + 1)
        {
            return Erreur.Invalide("La période demandée doit tomber dans une année plausible.");
        }

        Guid? siteId = perimetre.SiteImpose ?? requete.SiteId;
        (DateOnly debut, DateOnly fin) = Bornes(requete.Periode, date);
        int moisDansLaPeriode = ((fin.Year - debut.Year) * 12) + fin.Month - debut.Month + 1;
        DateOnly debutPrecedent = debut.AddMonths(-moisDansLaPeriode);
        DateOnly finPrecedente = debut.AddDays(-1);

        IReadOnlyList<Inscription> dossiers = await inscriptions.ListerParSiteAsync(null, ct);
        List<OperationCaisse> caisse = OperationCaisse.Lister(dossiers, await ventesComptoir.ListerParSiteAsync(null, ct))
            .Where(o => !o.EstAnnulee)
            .ToList();
        List<OperationCaisse> operations = caisse.Where(o => siteId is null || o.SiteId == siteId).ToList();

        // Une inscription annulée n'a jamais compté : ni nouvelle, ni terminée.
        List<Inscription> toutes = dossiers.Where(i => i.Statut != StatutInscription.Annulee).ToList();
        List<Inscription> duSite = toutes.Where(i => siteId is null || i.SiteId == siteId).ToList();

        List<OperationCaisse> dePeriode = Entre(operations, debut, fin);
        FinancesDto finances = new(
            Total(dePeriode),
            Total(Entre(operations, debutPrecedent, finPrecedente)),
            dePeriode.Count,
            Total(dePeriode.Where(p => p.Mode == ModePaiement.Especes)),
            Total(dePeriode.Where(p => p.Mode == ModePaiement.OrangeMoney)),
            Total(dePeriode.Where(p => p.Mode == ModePaiement.MtnMobileMoney)),
            Total(dePeriode.Where(p => p.Mode == ModePaiement.VirementBancaire)),
            Total(dePeriode.Where(p => p.Vente is null)),
            Total(dePeriode.Where(p => p.Vente is not null)));

        List<Inscription> actives = duSite.Where(i => EnCours(i, aujourdHui)).ToList();
        EffectifsDto effectifs = new(
            duSite.Count(i => Dans(i.DateDebut, debut, fin)),
            duSite.Count(i => Dans(i.DateDebut, debutPrecedent, finPrecedente)),
            actives.Count,
            duSite.Count(i => i.Statut == StatutInscription.Suspendue),
            duSite.Count(i => i.DateFin is { } f && Dans(f, debut, fin)),
            actives.Count(i => Dans(i.DateFinNiveau, aujourdHui, aujourdHui.AddDays(JoursAvantFinDeNiveau))),
            actives.Select(i => i.ApprenantId).Distinct().Count(),
            duSite.Count(i => i.NiveauFini(aujourdHui)));

        List<LangueEffectifDto> parLangue = actives
            .GroupBy(i => i.LangueId)
            .Select(g => new LangueEffectifDto(g.Key, g.Count()))
            .OrderByDescending(l => l.Actives)
            .ToList();

        IReadOnlyList<SiteBilanDto>? parSite = perimetre.SiteImpose is null
            ? await ComparerLesSites(toutes, caisse, debut, fin, aujourdHui, ct)
            : null;

        return Resultat<TableauDeBordDto>.Succes(new TableauDeBordDto(
            aujourdHui,
            siteId,
            requete.Periode,
            debut,
            fin,
            finances,
            Impayes(duSite, aujourdHui),
            effectifs,
            Evolution(duSite, operations, fin),
            parLangue,
            parSite));
    }

    private static (DateOnly Debut, DateOnly Fin) Bornes(PeriodeTableau periode, DateOnly date)
    {
        DateOnly debut = periode switch
        {
            PeriodeTableau.Annee => new DateOnly(date.Year, 1, 1),
            PeriodeTableau.Trimestre => new DateOnly(date.Year, ((date.Month - 1) / 3 * 3) + 1, 1),
            _ => new DateOnly(date.Year, date.Month, 1),
        };
        int mois = periode switch
        {
            PeriodeTableau.Annee => 12,
            PeriodeTableau.Trimestre => 3,
            _ => 1,
        };

        return (debut, debut.AddMonths(mois).AddDays(-1));
    }

    private static ImpayesTableauDto Impayes(IEnumerable<Inscription> inscriptions, DateOnly aujourdHui)
    {
        decimal frais = 0m;
        decimal cours = 0m;
        int dossiers = 0;
        foreach (Inscription inscription in inscriptions)
        {
            IReadOnlyList<SituationEcheance> retards = inscription.Impayes(aujourdHui);
            if (retards.Count == 0)
            {
                continue;
            }

            dossiers++;
            foreach (SituationEcheance retard in retards)
            {
                if (retard.Echeance.Type == TypeEcheance.FraisInscription)
                {
                    frais += retard.ResteAPayer.Valeur;
                }
                else
                {
                    cours += retard.ResteAPayer.Valeur;
                }
            }
        }

        return new ImpayesTableauDto(frais + cours, dossiers, frais, cours);
    }

    private static List<MoisDto> Evolution(IReadOnlyList<Inscription> inscriptions, IReadOnlyList<OperationCaisse> operations, DateOnly fin)
    {
        DateOnly premierMois = new DateOnly(fin.Year, fin.Month, 1).AddMonths(-11);

        return Enumerable.Range(0, 12)
            .Select(n =>
            {
                DateOnly debutDuMois = premierMois.AddMonths(n);
                DateOnly finDuMois = debutDuMois.AddMonths(1).AddDays(-1);
                return new MoisDto(
                    debutDuMois.Year,
                    debutDuMois.Month,
                    Total(Entre(operations, debutDuMois, finDuMois)),
                    inscriptions.Count(i => Dans(i.DateDebut, debutDuMois, finDuMois)));
            })
            .ToList();
    }

    private async Task<IReadOnlyList<SiteBilanDto>> ComparerLesSites(
        IReadOnlyList<Inscription> toutes, IReadOnlyList<OperationCaisse> caisse, DateOnly debut, DateOnly fin, DateOnly aujourdHui, CancellationToken ct)
    {
        ILookup<Guid, Inscription> parSite = toutes.ToLookup(i => i.SiteId);

        return (await sites.ListerAsync(ct))
            .OrderBy(s => s.Nom)
            .Select(site =>
            {
                List<Inscription> duSite = parSite[site.Id].ToList();
                List<Inscription> actives = duSite.Where(i => EnCours(i, aujourdHui)).ToList();
                return new SiteBilanDto(
                    site.Id,
                    site.Nom,
                    actives.Select(i => i.ApprenantId).Distinct().Count(),
                    actives.Count,
                    Total(Entre(caisse.Where(o => o.SiteId == site.Id), debut, fin)),
                    Impayes(duSite, aujourdHui).Montant);
            })
            .ToList();
    }

    private static bool EnCours(Inscription inscription, DateOnly aujourdHui) =>
        inscription.Statut == StatutInscription.Active && !inscription.NiveauFini(aujourdHui);

    private static bool Dans(DateOnly jour, DateOnly debut, DateOnly fin) => jour >= debut && jour <= fin;

    private static List<OperationCaisse> Entre(IEnumerable<OperationCaisse> operations, DateOnly debut, DateOnly fin) =>
        operations.Where(o => Dans(o.Le, debut, fin)).ToList();

    private static decimal Total(IEnumerable<OperationCaisse> operations) => operations.Sum(o => o.Montant);
}
