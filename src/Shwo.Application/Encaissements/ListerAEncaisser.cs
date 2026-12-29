using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Encaissements;

/// <param name="SiteId">Le site voulu. Une secrétaire reçoit toujours le sien.</param>
public sealed record ListerAEncaisserRequete(Guid? SiteId, Guid LangueId, Niveau Niveau);

/// <summary>Un apprenant qui doit encore payer pour ce cours : de quoi le reconnaître et savoir combien il reste.</summary>
/// <param name="EnRetard">Des frais impayés 7 jours après le début, ou un solde dû après la fin du niveau.</param>
public sealed record ApprenantAEncaisserDto(
    Guid InscriptionId,
    Guid ApprenantId,
    string Nom,
    string Prenom,
    string Telephone,
    StatutInscription Statut,
    decimal TotalDu,
    decimal TotalPaye,
    decimal ResteAPayer,
    DateOnly DateFinNiveau,
    bool EnRetard,
    DateTimeOffset? PhotoModifieeLe,
    string? Examen = null);

/// <summary>
/// L'assistant « Faire un encaissement » : pour une langue et un niveau, les apprenants du site qui doivent encore
/// payer, par ordre alphabétique. Une inscription soldée n'y figure pas ; une inscription terminée avec une dette, si.
/// </summary>
public sealed class ListerAEncaisser(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<IReadOnlyList<ApprenantAEncaisserDto>>> ExecuterAsync(
        ListerAEncaisserRequete requete, CancellationToken ct = default)
    {
        if (requete.LangueId == Guid.Empty)
        {
            return Erreur.Invalide("Choisissez la langue.");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        Guid? siteId = perimetre.SiteImpose ?? requete.SiteId;

        List<Inscription> dues = (await inscriptions.ListerParSiteAsync(siteId, ct))
            .Where(i => i.LangueId == requete.LangueId && i.Niveau == requete.Niveau)
            .Where(i => i.ResteAPayer.Valeur > 0)
            .ToList();

        Dictionary<Guid, Apprenant> parId = (await apprenants.ListerParIdsAsync(
                dues.Select(i => i.ApprenantId).Distinct().ToList(), ct))
            .ToDictionary(a => a.Id);

        List<ApprenantAEncaisserDto> liste = dues
            .Where(i => parId.ContainsKey(i.ApprenantId))
            .Select(i =>
            {
                Apprenant a = parId[i.ApprenantId];
                return new ApprenantAEncaisserDto(
                    i.Id,
                    a.Id,
                    a.Nom,
                    a.Prenom,
                    a.Telephone.Valeur,
                    i.Statut,
                    i.TotalDu.Valeur,
                    i.TotalRegle.Valeur,
                    i.ResteAPayer.Valeur,
                    i.DateFinNiveau,
                    i.Impayes(aujourdHui).Count > 0,
                    a.PhotoModifieeLe,
                    i.Examen);
            })
            .OrderBy(a => a.Nom, Recherche.OrdreAlphabetique)
            .ThenBy(a => a.Prenom, Recherche.OrdreAlphabetique)
            .ToList();

        return Resultat<IReadOnlyList<ApprenantAEncaisserDto>>.Succes(liste);
    }
}
