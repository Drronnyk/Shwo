using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Calendrier;

namespace Shwo.Application.Calendrier;

/// <param name="Fin">Le dernier jour fermé, compris.</param>
public sealed record JourFermeDto(Guid Id, string Nom, DateOnly Debut, DateOnly Fin)
{
    public static JourFermeDto Depuis(JourFerme j) => new(j.Id, j.Nom, j.Debut, j.Fin);
}

/// <param name="Fin">Null : un seul jour.</param>
public sealed record SaisieJourFerme(string Nom, DateOnly Debut, DateOnly? Fin);

/// <summary>Paramètres, Calendrier : les jours fériés et les fermetures du centre, dans l'ordre des dates.</summary>
public sealed class ListerJoursFermes(IJourFermeDepot jours)
{
    public async Task<IReadOnlyList<JourFermeDto>> ExecuterAsync(CancellationToken ct = default) =>
        (await jours.ListerAsync(ct)).Select(JourFermeDto.Depuis).ToList();
}

public sealed class CreerJourFerme(IJourFermeDepot jours, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<JourFermeDto>> ExecuterAsync(SaisieJourFerme saisie, CancellationToken ct = default)
    {
        JourFerme jour = JourFerme.Creer(saisie.Nom, saisie.Debut, saisie.Fin ?? saisie.Debut);
        jours.Ajouter(jour);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<JourFermeDto>.Succes(JourFermeDto.Depuis(jour));
    }
}

public sealed class ModifierJourFerme(IJourFermeDepot jours, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<JourFermeDto>> ExecuterAsync(Guid id, SaisieJourFerme saisie, CancellationToken ct = default)
    {
        JourFerme? jour = await jours.TrouverAsync(id, ct);
        if (jour is null)
        {
            return Erreur.Introuvable("Le jour fermé");
        }

        jour.Modifier(saisie.Nom, saisie.Debut, saisie.Fin ?? saisie.Debut);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<JourFermeDto>.Succes(JourFermeDto.Depuis(jour));
    }
}

/// <summary>Efface un jour fermé. Rien n'en dépend : les sessions ne font que l'afficher.</summary>
public sealed class SupprimerJourFerme(IJourFermeDepot jours, IUniteDeTravail uniteDeTravail)
{
    /// <returns>Null si le jour est effacé, l'erreur sinon.</returns>
    public async Task<Erreur?> ExecuterAsync(Guid id, CancellationToken ct = default)
    {
        JourFerme? jour = await jours.TrouverAsync(id, ct);
        if (jour is null)
        {
            return Erreur.Introuvable("Le jour fermé");
        }

        jours.Supprimer(jour);
        await uniteDeTravail.SauvegarderAsync(ct);
        return null;
    }
}

public sealed record AjouterJoursFeriesCommande(int Annee);

/// <summary>
/// Ajoute d'un coup les jours fériés du Cameroun d'une année. Une date déjà fermée est laissée telle quelle :
/// on peut relancer sans créer de doublon.
/// </summary>
public sealed class AjouterJoursFeries(IJourFermeDepot jours, IUniteDeTravail uniteDeTravail)
{
    /// <returns>Tous les jours fermés du centre, les nouveaux compris.</returns>
    public async Task<IReadOnlyList<JourFermeDto>> ExecuterAsync(AjouterJoursFeriesCommande commande, CancellationToken ct = default)
    {
        IReadOnlyList<JourFerme> existants = await jours.ListerAsync(ct);
        List<JourFerme> nouveaux = JoursFeriesCameroun.De(commande.Annee)
            .Where(f => !existants.Any(j => j.Couvre(f.Date)))
            .Select(f => JourFerme.Creer(f.Nom, f.Date, f.Date))
            .ToList();

        nouveaux.ForEach(jours.Ajouter);
        await uniteDeTravail.SauvegarderAsync(ct);
        return existants.Concat(nouveaux).OrderBy(j => j.Debut).ThenBy(j => j.Fin).Select(JourFermeDto.Depuis).ToList();
    }
}
