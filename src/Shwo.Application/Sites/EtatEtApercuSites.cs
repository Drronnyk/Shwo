using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Sites;

/// <summary>
/// Fermer un site arrête les nouvelles inscriptions et les nouveaux comptes ; le rouvrir les rend possibles.
/// Rien n'est supprimé : apprenants, dossiers et paiements du site restent consultables et payables.
/// </summary>
public sealed class ChangerEtatSite(ISiteDepot sites, IUniteDeTravail uniteDeTravail, LimitesDuForfait limites)
{
    public async Task<Resultat<SiteDto>> FermerAsync(Guid siteId, CancellationToken ct = default)
    {
        // TrouverAsync suit le site pour l'enregistrer ; la liste (lue sans suivi) sert seulement à compter.
        Site? site = await sites.TrouverAsync(siteId, ct);
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        // Sans site ouvert, le centre ne pourrait plus rien inscrire du tout.
        IReadOnlyList<Site> tous = await sites.ListerAsync(ct);
        if (site.Actif && tous.Count(s => s.Actif) == 1)
        {
            return Erreur.Conflit("Le centre doit garder au moins un site ouvert : ouvrez-en un autre avant de fermer celui-ci.");
        }

        site.Fermer();
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<SiteDto>.Succes(SiteDto.Depuis(site));
    }

    public async Task<Resultat<SiteDto>> RouvrirAsync(Guid siteId, CancellationToken ct = default)
    {
        Site? site = await sites.TrouverAsync(siteId, ct);
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        if (!site.Actif && await limites.RefusAsync(RessourceForfait.Emplacements, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        site.Rouvrir();
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<SiteDto>.Succes(SiteDto.Depuis(site));
    }
}

/// <summary>Un site d'un coup d'œil : ses effectifs aujourd'hui et son personnel.</summary>
/// <param name="ApprenantsActifs">Les apprenants qui suivent au moins un cours en ce moment (une personne compte une fois).</param>
/// <param name="InscriptionsEnCours">Les cours suivis en ce moment (inscriptions actives).</param>
/// <param name="Secretaires">Les secrétaires actives rattachées au site.</param>
/// <param name="Enseignants">Les enseignants actifs rattachés au site.</param>
/// <param name="Responsable">« Prénom Nom » du responsable, s'il est désigné et toujours actif.</param>
public sealed record ApercuSiteDto(
    Guid SiteId, int ApprenantsActifs, int InscriptionsEnCours, int Secretaires, int Enseignants, string? Responsable);

/// <summary>
/// L'aperçu de chaque site pour l'onglet Sites. Les langues ouvertes viennent du référentiel, déjà à l'écran.
/// </summary>
/// <remarks>En mémoire, comme les autres listes : un centre compte quelques sites et quelques centaines d'inscriptions.</remarks>
public sealed class ApercuSites(
    ISiteDepot sites, IInscriptionDepot inscriptions, IMembrePersonnelDepot membres, TimeProvider horloge)
{
    public async Task<IReadOnlyList<ApercuSiteDto>> ExecuterAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Site> tous = await sites.ListerAsync(ct);
        DateOnly aujourdHui = horloge.AujourdHui();
        ILookup<Guid, Inscription> actives = (await inscriptions.ListerParSiteAsync(null, ct))
            .Where(i => i.Statut == StatutInscription.Active && !i.NiveauFini(aujourdHui))
            .ToLookup(i => i.SiteId);
        List<MembrePersonnel> personnel = (await membres.ListerParSiteAsync(null, ct)).Where(m => m.Actif).ToList();

        return tous
            .Select(site =>
            {
                MembrePersonnel? responsable = personnel.SingleOrDefault(m => m.Id == site.ResponsableId);
                return new ApercuSiteDto(
                    site.Id,
                    actives[site.Id].Select(i => i.ApprenantId).Distinct().Count(),
                    actives[site.Id].Count(),
                    personnel.Count(m => m.SiteId == site.Id && m.Role == RolePersonnel.Secretaire),
                    personnel.Count(m => m.SiteId == site.Id && m.Role == RolePersonnel.Enseignant),
                    responsable is null ? null : $"{responsable.Prenom} {responsable.Nom}");
            })
            .ToList();
    }
}

/// <summary>Le refus commun à tout ce qui crée du nouveau sur un site fermé.</summary>
internal static class SiteFerme
{
    /// <param name="quoi">Ce qui est refusé : « nouvelles inscriptions », « nouveaux comptes »…</param>
    public static Erreur? Refus(Site site, string quoi) =>
        site.Actif ? null : Erreur.Conflit($"Le site {site.Nom} est fermé : il n'accepte plus de {quoi}.");
}
