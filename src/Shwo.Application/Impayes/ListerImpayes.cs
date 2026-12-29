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
/// <param name="EcheancesEnRetard">Le nombre d'échéances en retard (frais et/ou solde du niveau).</param>
/// <param name="MontantEnRetard">Ce qui reste à payer sur ces échéances-là.</param>
/// <param name="PlusAncienneEcheance">La date de la plus ancienne échéance en retard.</param>
/// <param name="JoursDeRetard">Le nombre de jours écoulés depuis cette date.</param>
/// <param name="ResteAPayer">Tout ce qui reste dû sur le dossier, retards et échéances encore dans leur délai.</param>
/// <param name="TypesEnRetard">Ce qui est en retard, de la plus ancienne échéance à la plus récente : de quoi dire à l'apprenant ce qu'on lui réclame.</param>
/// <param name="DateFinNiveau">La fin du niveau : le solde du niveau est en retard dès le lendemain.</param>
/// <param name="Email">Null : on ne peut pas le relancer par e-mail, il reste WhatsApp et le téléphone.</param>
/// <param name="RelanceLe">La dernière relance, par e-mail ou par WhatsApp. Null : jamais relancé.</param>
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
    decimal ResteAPayer,
    IReadOnlyList<TypeEcheance> TypesEnRetard,
    DateOnly DateFinNiveau,
    DateTimeOffset? PhotoModifieeLe,
    string? Examen = null,
    string? Email = null,
    DateTimeOffset? RelanceLe = null);

/// <summary>La liste du jour, du retard le plus ancien au plus récent, avec le total à recouvrer.</summary>
public sealed record ListeImpayesDto(DateOnly Date, decimal MontantTotal, IReadOnlyList<ImpayeDto> Dossiers);

/// <summary>
/// Les impayés d'un site : des frais non soldés 7 jours après le début, ou un solde du niveau
/// encore dû le lendemain de la fin du niveau (règle du domaine, Inscription.Impayes).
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
            inscription.ResteAPayer.Valeur,
            retards.Select(r => r.Echeance.Type).ToList(),
            inscription.DateFinNiveau,
            apprenant.PhotoModifieeLe,
            inscription.Examen,
            apprenant.Email,
            inscription.RelanceLe);
    }
}
