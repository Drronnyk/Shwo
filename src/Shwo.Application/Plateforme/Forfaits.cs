using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Plateforme;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Plateforme;

/// <param name="PrixMensuelFcfa">Null : prix sur demande.</param>
/// <param name="PrixImportFcfa">Payé une seule fois. Null : sur demande ; zéro : offert.</param>
public sealed record ForfaitDto(
    Guid Id, string Nom, string PourQui, decimal? PrixMensuelFcfa, decimal? PrixImportFcfa,
    LimitesForfait Limites, string Support, bool MisEnAvant, bool Publie)
{
    public static ForfaitDto Depuis(Forfait f) => new(
        f.Id, f.Nom, f.PourQui, f.PrixMensuel?.Valeur, f.PrixImport?.Valeur, f.Limites, f.Support, f.MisEnAvant, f.Publie);

    internal static IReadOnlyList<ForfaitDto> Depuis(IEnumerable<Forfait> forfaits) =>
        forfaits.OrderBy(f => f.Ordre).Select(Depuis).ToList();
}

public sealed record SaisieForfait(
    string Nom, string PourQui, decimal? PrixMensuelFcfa, decimal? PrixImportFcfa,
    LimitesForfait Limites, string Support, bool MisEnAvant, bool Publie)
{
    internal ReglagesForfait VersReglages() =>
        new(Nom, PourQui, Prix(PrixMensuelFcfa), Prix(PrixImportFcfa), Limites, Support);

    private static Montant? Prix(decimal? valeur) => valeur is null ? null : Montant.Creer(valeur.Value);
}

/// <param name="Ids">Tous les forfaits, dans l'ordre voulu.</param>
public sealed record OrdonnerForfaitsCommande(IReadOnlyList<Guid> Ids);

public sealed class ListerForfaits(IForfaitDepot forfaits)
{
    /// <summary>Pour l'administrateur : les forfaits masqués compris.</summary>
    public async Task<IReadOnlyList<ForfaitDto>> TousAsync(CancellationToken ct = default) =>
        ForfaitDto.Depuis(await forfaits.ListerAsync(ct));

    /// <summary>Pour la page d'accueil publique.</summary>
    public async Task<IReadOnlyList<ForfaitDto>> PubliesAsync(CancellationToken ct = default) =>
        ForfaitDto.Depuis((await forfaits.ListerAsync(ct)).Where(f => f.Publie));
}

// Chaque écriture renvoie toute la liste : mettre un forfait en avant en change un autre, l'écran doit les montrer tous à jour.

public sealed class CreerForfait(IForfaitDepot forfaits, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<IReadOnlyList<ForfaitDto>>> ExecuterAsync(SaisieForfait saisie, CancellationToken ct = default)
    {
        List<Forfait> liste = await forfaits.ListerAsync(ct);
        Forfait nouveau = Forfait.Creer(saisie.VersReglages(), liste.Count == 0 ? 1 : liste.Max(f => f.Ordre) + 1);
        if (ReglesForfaits.NomDejaPris(liste, nouveau.Nom, nouveau.Id) is Erreur doublon)
        {
            return doublon;
        }

        forfaits.Ajouter(nouveau);
        liste.Add(nouveau);
        ReglesForfaits.Presenter(liste, nouveau, saisie);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<IReadOnlyList<ForfaitDto>>.Succes(ForfaitDto.Depuis(liste));
    }
}

public sealed class ModifierForfait(IForfaitDepot forfaits, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<IReadOnlyList<ForfaitDto>>> ExecuterAsync(Guid id, SaisieForfait saisie, CancellationToken ct = default)
    {
        List<Forfait> liste = await forfaits.ListerAsync(ct);
        Forfait? forfait = liste.Find(f => f.Id == id);
        if (forfait is null)
        {
            return Erreur.Introuvable("Le forfait");
        }

        if (ReglesForfaits.NomDejaPris(liste, saisie.Nom, id) is Erreur doublon)
        {
            return doublon;
        }

        forfait.Modifier(saisie.VersReglages());
        ReglesForfaits.Presenter(liste, forfait, saisie);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<IReadOnlyList<ForfaitDto>>.Succes(ForfaitDto.Depuis(liste));
    }
}

/// <summary>Efface un forfait, sauf si un centre y est abonné : son abonnement n'aurait plus de sens.</summary>
public sealed class SupprimerForfait(IForfaitDepot forfaits, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<IReadOnlyList<ForfaitDto>>> ExecuterAsync(Guid id, CancellationToken ct = default)
    {
        List<Forfait> liste = await forfaits.ListerAsync(ct);
        Forfait? forfait = liste.Find(f => f.Id == id);
        if (forfait is null)
        {
            return Erreur.Introuvable("Le forfait");
        }

        if (await forfaits.EstUtiliseAsync(id, ct))
        {
            return Erreur.Conflit(
                "Au moins un centre est abonné à ce forfait. Changez d'abord son abonnement, ou masquez le forfait pour ne plus le proposer.");
        }

        forfaits.Supprimer(forfait);
        liste.Remove(forfait);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<IReadOnlyList<ForfaitDto>>.Succes(ForfaitDto.Depuis(liste));
    }
}

public sealed class OrdonnerForfaits(IForfaitDepot forfaits, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<IReadOnlyList<ForfaitDto>>> ExecuterAsync(OrdonnerForfaitsCommande commande, CancellationToken ct = default)
    {
        List<Forfait> liste = await forfaits.ListerAsync(ct);
        if (commande.Ids.Count != liste.Count || !commande.Ids.ToHashSet().SetEquals(liste.Select(f => f.Id)))
        {
            return Erreur.Conflit("La liste des forfaits a changé entre-temps : actualisez la page, puis réessayez.");
        }

        for (int i = 0; i < commande.Ids.Count; i++)
        {
            liste.Single(f => f.Id == commande.Ids[i]).Placer(i + 1);
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<IReadOnlyList<ForfaitDto>>.Succes(ForfaitDto.Depuis(liste));
    }
}

/// <summary>Les règles qui portent sur le catalogue entier, et non sur un seul forfait.</summary>
internal static class ReglesForfaits
{
    public static Erreur? NomDejaPris(IEnumerable<Forfait> liste, string? nom, Guid sauf) =>
        liste.Any(f => f.Id != sauf && string.Equals(f.Nom, nom?.Trim(), StringComparison.CurrentCultureIgnoreCase))
            ? Erreur.Conflit("Un autre forfait porte déjà ce nom.")
            : null;

    /// <summary>Publie ou masque le forfait. S'il est mis en avant, il prend la place de celui qui l'était.</summary>
    public static void Presenter(IEnumerable<Forfait> liste, Forfait forfait, SaisieForfait saisie)
    {
        if (saisie.MisEnAvant)
        {
            foreach (Forfait autre in liste)
            {
                autre.MettreEnAvant(false);
            }
        }

        forfait.MettreEnAvant(saisie.MisEnAvant);
        forfait.Publier(saisie.Publie);
    }
}
