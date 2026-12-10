using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Referentiel;

public sealed record TarifDto(Guid Id, Guid LangueId, Guid SiteId, Niveau Niveau, decimal Mensualite)
{
    public static TarifDto Depuis(Tarif tarif) => new(tarif.Id, tarif.LangueId, tarif.SiteId, tarif.Niveau, tarif.Mensualite.Valeur);
}

public sealed record CreerTarifCommande(Guid LangueId, Guid SiteId, Niveau Niveau, decimal Mensualite);

/// <summary>
/// US-03 : le directeur fixe la mensualité d'une langue à un niveau, dans un site.
/// Un seul tarif par langue, par niveau et par site.
/// </summary>
public sealed class CreerTarif(ILangueDepot langues, ISiteDepot sites, ITarifDepot tarifs, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerTarifCommande commande, CancellationToken ct = default)
    {
        if (await langues.TrouverAsync(commande.LangueId, ct) is null)
        {
            return Erreur.Introuvable("La langue");
        }

        if (await sites.TrouverAsync(commande.SiteId, ct) is null)
        {
            return Erreur.Introuvable("Le site");
        }

        if (await tarifs.ExisteAsync(commande.LangueId, commande.SiteId, commande.Niveau, ct))
        {
            return Erreur.Conflit($"Un tarif existe déjà pour cette langue au niveau {commande.Niveau} sur ce site.");
        }

        Tarif tarif = Tarif.Creer(commande.LangueId, commande.SiteId, commande.Niveau, Montant.Creer(commande.Mensualite));

        tarifs.Ajouter(tarif);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(tarif.Id);
    }
}

public sealed record ModifierTarifCommande(Guid TarifId, decimal Mensualite);

/// <summary>
/// US-03 : le directeur change la mensualité d'un tarif. La langue, le site et le niveau, eux, ne changent pas.
/// Les inscriptions existantes ne sont pas touchées : elles ont copié le prix à leur création.
/// </summary>
public sealed class ModifierTarif(ITarifDepot tarifs, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<TarifDto>> ExecuterAsync(ModifierTarifCommande commande, CancellationToken ct = default)
    {
        Tarif? tarif = await tarifs.TrouverAsync(commande.TarifId, ct);
        if (tarif is null)
        {
            return Erreur.Introuvable("Le tarif");
        }

        tarif.ModifierMensualite(Montant.Creer(commande.Mensualite));
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<TarifDto>.Succes(TarifDto.Depuis(tarif));
    }
}

/// <summary>Une case de la grille : la mensualité d'un niveau dans un site. Null : pas de prix, la case est vidée.</summary>
public sealed record CaseGrilleTarifs(Guid SiteId, Niveau Niveau, decimal? Mensualite);

public sealed record DefinirGrilleTarifsCommande(Guid LangueId, IReadOnlyList<CaseGrilleTarifs> Cases);

/// <summary>
/// Le directeur enregistre d'un coup la grille niveau × site d'une langue, comme il la voit à l'écran.
/// Les cases absentes de la commande ne changent pas ; une case vide retire le prix.
/// Les inscriptions déjà faites gardent leur mensualité.
/// </summary>
public sealed class DefinirGrilleTarifs(
    ILangueDepot langues,
    ISiteDepot sites,
    ITarifDepot tarifs,
    IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<IReadOnlyList<TarifDto>>> ExecuterAsync(DefinirGrilleTarifsCommande commande, CancellationToken ct = default)
    {
        if (await langues.TrouverAsync(commande.LangueId, ct) is null)
        {
            return Erreur.Introuvable("La langue");
        }

        HashSet<Guid> sitesConnus = (await sites.ListerAsync(ct)).Select(s => s.Id).ToHashSet();
        if (commande.Cases.Any(c => !sitesConnus.Contains(c.SiteId)))
        {
            return Erreur.Introuvable("Le site");
        }

        if (commande.Cases.GroupBy(c => (c.SiteId, c.Niveau)).Any(g => g.Count() > 1))
        {
            return Erreur.Invalide("Une même case de la grille apparaît deux fois.");
        }

        // Tous les montants sont vérifiés avant de toucher la grille : une erreur ne la laisse pas à moitié changée.
        Dictionary<(Guid, Niveau), Montant?> montants = commande.Cases.ToDictionary(
            c => (c.SiteId, c.Niveau),
            c => c.Mensualite is { } valeur && valeur > 0 ? Montant.Creer(valeur) : null);

        List<Tarif> grille = (await tarifs.ListerParLangueAsync(commande.LangueId, ct)).ToList();

        foreach (((Guid siteId, Niveau niveau), Montant? mensualite) in montants)
        {
            Tarif? existant = grille.SingleOrDefault(t => t.SiteId == siteId && t.Niveau == niveau);

            if (mensualite is null)
            {
                if (existant is not null)
                {
                    tarifs.Retirer(existant);
                    grille.Remove(existant);
                }
            }
            else if (existant is null)
            {
                Tarif nouveau = Tarif.Creer(commande.LangueId, siteId, niveau, mensualite);
                tarifs.Ajouter(nouveau);
                grille.Add(nouveau);
            }
            else
            {
                existant.ModifierMensualite(mensualite);
            }
        }

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<IReadOnlyList<TarifDto>>.Succes(grille.Select(TarifDto.Depuis).ToList());
    }
}

public sealed class ListerTarifs(ITarifDepot tarifs)
{
    public async Task<IReadOnlyList<TarifDto>> ExecuterAsync(CancellationToken ct = default) =>
        (await tarifs.ListerAsync(ct)).Select(TarifDto.Depuis).ToList();
}
