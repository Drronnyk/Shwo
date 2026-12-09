using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Impayes;

/// <param name="SiteId">Le site voulu. Null : tous les sites (directeur seulement).</param>
public sealed record ListerImpayesRequete(Guid? SiteId);

/// <summary>Un dossier en retard : de quoi appeler l'apprenant et savoir combien lui réclamer.</summary>
/// <param name="EcheancesEnRetard">Les échéances non soldées plus de 7 jours après leur date.</param>
/// <param name="MontantEnRetard">Ce qui reste à payer sur ces échéances-là.</param>
/// <param name="PlusAncienneEcheance">La date de la plus ancienne échéance en retard.</param>
/// <param name="JoursDeRetard">Le nombre de jours écoulés depuis cette date.</param>
/// <param name="ResteAPayer">Tout ce qui reste dû sur le dossier, retards et échéances encore dans leur délai.</param>
public sealed record ImpayeDto(
    Guid InscriptionId,
    Guid ApprenantId,
    string Nom,
    string Prenom,
    string Telephone,
    Guid SiteId,
    Guid LangueId,
    Niveau Niveau,
    StatutInscription Statut,
    int EcheancesEnRetard,
    decimal MontantEnRetard,
    DateOnly PlusAncienneEcheance,
    int JoursDeRetard,
    decimal ResteAPayer);

/// <summary>La liste du jour, du retard le plus ancien au plus récent, avec le total à recouvrer.</summary>
public sealed record ListeImpayesDto(DateOnly Date, decimal MontantTotal, IReadOnlyList<ImpayeDto> Dossiers);

/// <summary>
/// Les impayés d'un site : les dossiers dont au moins une échéance n'est pas soldée
/// plus de 7 jours après sa date (règle du domaine, Inscription.Impayes).
/// </summary>
/// <remarks>
/// Une secrétaire voit toujours son site, quel que soit le site demandé (comme pour la recherche).
/// Les inscriptions terminées sont incluses : arrêter les cours n'efface pas une dette.
/// </remarks>
public sealed class ListerImpayes(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<ListeImpayesDto> ExecuterAsync(ListerImpayesRequete requete, CancellationToken ct = default)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        IReadOnlyList<Inscription> duSite = await inscriptions.ListerParSiteAsync(perimetre.SiteImpose ?? requete.SiteId, ct);

        List<(Inscription Inscription, IReadOnlyList<SituationEcheance> Retards)> enRetard = [];
        foreach (Inscription inscription in duSite)
        {
            // Au cas où la tâche de nuit n'est pas encore passée : même calcul que la fiche, sans sauvegarde.
            inscription.GenererEcheancesJusquAu(aujourdHui);
            IReadOnlyList<SituationEcheance> retards = inscription.Impayes(aujourdHui);
            if (retards.Count > 0)
            {
                enRetard.Add((inscription, retards));
            }
        }

        // Les noms des apprenants, en une seule requête pour toute la liste.
        Dictionary<Guid, Apprenant> parId = (await apprenants.ListerParIdsAsync(
                enRetard.Select(d => d.Inscription.ApprenantId).Distinct().ToList(), ct))
            .ToDictionary(a => a.Id);

        List<ImpayeDto> dossiers = enRetard
            .Select(d => VersLigne(d.Inscription, d.Retards, parId[d.Inscription.ApprenantId], aujourdHui))
            .OrderBy(l => l.PlusAncienneEcheance)
            .ThenByDescending(l => l.MontantEnRetard)
            .ThenBy(l => l.Nom)
            .ToList();

        return new ListeImpayesDto(aujourdHui, dossiers.Sum(l => l.MontantEnRetard), dossiers);
    }

    private static ImpayeDto VersLigne(
        Inscription inscription,
        IReadOnlyList<SituationEcheance> retards,
        Apprenant apprenant,
        DateOnly aujourdHui)
    {
        DateOnly plusAncienne = retards.Min(r => r.Echeance.DateEcheance);
        Montant montant = retards.Aggregate(Montant.Zero, (total, r) => total + r.ResteAPayer);

        return new ImpayeDto(
            inscription.Id,
            apprenant.Id,
            apprenant.Nom,
            apprenant.Prenom,
            apprenant.Telephone.Valeur,
            inscription.SiteId,
            inscription.LangueId,
            inscription.Niveau,
            inscription.Statut,
            retards.Count,
            montant.Valeur,
            plusAncienne,
            aujourdHui.DayNumber - plusAncienne.DayNumber,
            inscription.ResteAPayer.Valeur);
    }
}
