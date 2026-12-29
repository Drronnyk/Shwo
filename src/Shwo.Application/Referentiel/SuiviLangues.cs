using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Referentiel;

/// <summary>
/// Où en est une langue sur un site. Elle est prête — proposée à l'inscription — quand elle y est ouverte
/// et qu'au moins un de ses niveaux y a un prix. Un site ne propose que les niveaux auxquels il a donné un prix :
/// un niveau sans prix n'y est pas proposé, et ce n'est pas un oubli.
/// </summary>
/// <param name="NiveauxProposes">Les niveaux de la langue qui ont un prix sur ce site.</param>
public sealed record PreparationSiteDto(Guid SiteId, bool Ouverte, bool SansNiveau, IReadOnlyList<Niveau> NiveauxProposes)
{
    public bool Prete => Ouverte && NiveauxProposes.Count > 0;

    public static PreparationSiteDto Evaluer(Langue langue, Guid siteId, IEnumerable<Tarif> tarifs)
    {
        HashSet<Niveau> tarifes = tarifs
            .Where(t => t.LangueId == langue.Id && t.SiteId == siteId)
            .Select(t => t.Niveau)
            .ToHashSet();

        return new PreparationSiteDto(
            siteId,
            langue.EstActiveSur(siteId),
            langue.Niveaux.Count == 0,
            langue.Niveaux.Select(n => n.Niveau).Where(tarifes.Contains).ToList());
    }
}

/// <param name="Inscrits">Les inscriptions en cours (actives ou suspendues, niveau pas encore fini).</param>
/// <param name="Encaisse">Tout ce qui a été payé sur ses inscriptions, paiements annulés exclus.</param>
public sealed record ApercuLangueDto(Guid LangueId, int Inscrits, decimal Encaisse, IReadOnlyList<PreparationSiteDto> Sites);

/// <summary>
/// Les cartes de l'onglet Langues : pour chaque langue, ses inscrits, ce qu'elle a rapporté,
/// et si elle est prête site par site. Une secrétaire ne voit que son site.
/// </summary>
public sealed class ApercuLangues(
    ILangueDepot langues,
    ISiteDepot sites,
    ITarifDepot tarifs,
    IInscriptionDepot inscriptions,
    IPerimetreUtilisateur perimetre,
    TimeProvider horloge)
{
    /// <param name="siteId">Le site choisi en haut ; null : tous les sites (pour le directeur).</param>
    public async Task<IReadOnlyList<ApercuLangueDto>> ExecuterAsync(Guid? siteId, CancellationToken ct = default)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        Guid? site = perimetre.SiteImpose ?? siteId;

        IReadOnlyList<Langue> toutes = await langues.ListerAsync(ct);
        IReadOnlyList<Tarif> grille = await tarifs.ListerAsync(ct);
        List<Guid> sitesVus = site is { } un ? [un] : (await sites.ListerAsync(ct)).Select(s => s.Id).ToList();
        ILookup<Guid, Inscription> parLangue = (await inscriptions.ListerParSiteAsync(site, ct)).ToLookup(i => i.LangueId);

        return toutes
            .Select(langue => new ApercuLangueDto(
                langue.Id,
                parLangue[langue.Id].Count(i => i.EstEnCours(aujourdHui)),
                parLangue[langue.Id].Sum(i => i.TotalPaye.Valeur),
                sitesVus.Select(s => PreparationSiteDto.Evaluer(langue, s, grille)).ToList()))
            .ToList();
    }
}

public sealed record ChiffresDto(int Inscrits, decimal Encaisse);

public sealed record ChiffresNiveauDto(Niveau Niveau, int Inscrits, decimal Encaisse);

public sealed record ChiffresSiteDto(Guid SiteId, int Inscrits, decimal Encaisse);

public sealed record StatistiquesLangueDto(
    Guid LangueId,
    ChiffresDto Total,
    IReadOnlyList<ChiffresNiveauDto> ParNiveau,
    IReadOnlyList<ChiffresSiteDto> ParSite);

/// <summary>
/// L'onglet Statistiques d'une langue : inscrits et encaissements par niveau et par site.
/// Tous les niveaux CECRL sont listés, même à zéro, pour comparer d'un coup d'œil.
/// </summary>
public sealed class StatistiquesLangue(
    ILangueDepot langues,
    ISiteDepot sites,
    IInscriptionDepot inscriptions,
    IPerimetreUtilisateur perimetre,
    TimeProvider horloge)
{
    public async Task<Resultat<StatistiquesLangueDto>> ExecuterAsync(Guid langueId, Guid? siteId, CancellationToken ct = default)
    {
        Langue? langue = await langues.TrouverAsync(langueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        Guid? site = perimetre.SiteImpose ?? siteId;
        List<Inscription> dossiers = (await inscriptions.ListerParSiteAsync(site, ct))
            .Where(i => i.LangueId == langueId)
            .ToList();
        IEnumerable<Guid> sitesVus = site is { } un ? [un] : (await sites.ListerAsync(ct)).Select(s => s.Id);

        return Resultat<StatistiquesLangueDto>.Succes(new StatistiquesLangueDto(
            langueId,
            new ChiffresDto(dossiers.Count(i => i.EstEnCours(aujourdHui)), dossiers.Sum(i => i.TotalPaye.Valeur)),
            Enum.GetValues<Niveau>()
                .Select(n => new ChiffresNiveauDto(
                    n,
                    dossiers.Count(i => i.Niveau == n && i.EstEnCours(aujourdHui)),
                    dossiers.Where(i => i.Niveau == n).Sum(i => i.TotalPaye.Valeur)))
                .ToList(),
            sitesVus
                .Select(s => new ChiffresSiteDto(
                    s,
                    dossiers.Count(i => i.SiteId == s && i.EstEnCours(aujourdHui)),
                    dossiers.Where(i => i.SiteId == s).Sum(i => i.TotalPaye.Valeur)))
                .ToList()));
    }
}

/// <param name="Niveaux">Les niveaux qu'il prend. Vide : tous les niveaux de la langue.</param>
public sealed record EnseignantLangueDto(
    Guid MembreId, string Nom, string Prenom, Guid? SiteId, bool Actif, IReadOnlyList<Niveau> Niveaux, DateTimeOffset? PhotoModifieeLe)
{
    public static EnseignantLangueDto Depuis(MembrePersonnel membre, Guid langueId) => new(
        membre.Id, membre.Nom, membre.Prenom, membre.SiteId, membre.Actif, membre.NiveauxPour(langueId), membre.PhotoModifieeLe);
}

/// <summary>L'onglet Enseignants : qui enseigne la langue, sur quel site, à quels niveaux. Une secrétaire voit son site.</summary>
public sealed class ListerEnseignantsLangue(
    ILangueDepot langues,
    IMembrePersonnelDepot personnel,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<IReadOnlyList<EnseignantLangueDto>>> ExecuterAsync(Guid langueId, CancellationToken ct = default)
    {
        if (await langues.TrouverAsync(langueId, ct) is null)
        {
            return Erreur.Introuvable("La langue");
        }

        IReadOnlyList<EnseignantLangueDto> enseignants = (await personnel.ListerParSiteAsync(perimetre.SiteImpose, ct))
            .Where(m => m.Role == RolePersonnel.Enseignant && m.LanguesEnseignees.Contains(langueId))
            .OrderByDescending(m => m.Actif)
            .ThenBy(m => m.Nom)
            .ThenBy(m => m.Prenom)
            .Select(m => EnseignantLangueDto.Depuis(m, langueId))
            .ToList();

        return Resultat<IReadOnlyList<EnseignantLangueDto>>.Succes(enseignants);
    }
}

public sealed record DefinirNiveauxEnseignantCommande(Guid LangueId, Guid MembreId, IReadOnlyList<Niveau> Niveaux);

/// <summary>
/// Le directeur précise les niveaux qu'un enseignant prend dans une langue. Seuls les niveaux que la langue
/// propose sont acceptés. Une liste vide : tous les niveaux.
/// </summary>
public sealed class DefinirNiveauxEnseignant(
    ILangueDepot langues,
    IMembrePersonnelDepot personnel,
    IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<EnseignantLangueDto>> ExecuterAsync(DefinirNiveauxEnseignantCommande commande, CancellationToken ct = default)
    {
        Langue? langue = await langues.TrouverAsync(commande.LangueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        MembrePersonnel? membre = await personnel.TrouverAsync(commande.MembreId, ct);
        if (membre is null || !membre.LanguesEnseignees.Contains(langue.Id))
        {
            return Erreur.Introuvable("L'enseignant de cette langue");
        }

        List<Niveau> nonProposes = commande.Niveaux.Where(n => !langue.Propose(n)).Distinct().ToList();
        if (nonProposes.Count > 0)
        {
            return Erreur.Invalide(
                $"{langue.Nom} ne propose pas le niveau {string.Join(", ", nonProposes)} : ajoutez-le d'abord dans l'onglet Niveaux.");
        }

        membre.DefinirNiveaux(langue.Id, commande.Niveaux);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<EnseignantLangueDto>.Succes(EnseignantLangueDto.Depuis(membre, langue.Id));
    }
}
