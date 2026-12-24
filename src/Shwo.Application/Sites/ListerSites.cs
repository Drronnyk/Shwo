using Shwo.Application.Abstractions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Sites;

/// <summary>Un jour d'ouverture : « Monday, 08:00, 18:00 ».</summary>
public sealed record HoraireDto(DayOfWeek Jour, TimeOnly Ouverture, TimeOnly Fermeture);

/// <summary>Un point sur la carte, en degrés décimaux : « 4.0511, 9.7021 ».</summary>
public sealed record PositionDto(decimal Latitude, decimal Longitude);

/// <param name="Telephone">Au format international (« +237233420000 »), ou null.</param>
/// <param name="Actif">Faux quand le site est fermé : plus de nouvelles inscriptions ni de nouveaux comptes.</param>
/// <param name="Horaires">Les jours d'ouverture, du lundi au dimanche. Un jour absent est fermé.</param>
/// <param name="Position">Le point exact sur la carte, ou null si le site n'a pas été placé.</param>
/// <param name="Pays">Le code ISO à deux lettres (« CM »).</param>
public sealed record SiteDto(
    Guid Id,
    string Nom,
    string Ville,
    string? Adresse = null,
    string? Telephone = null,
    Guid? ResponsableId = null,
    bool Actif = true,
    IReadOnlyList<HoraireDto>? Horaires = null,
    PositionDto? Position = null,
    string Pays = Site.PaysParDefaut)
{
    public static SiteDto Depuis(Site site) => new(
        site.Id,
        site.Nom,
        site.Ville,
        site.Adresse,
        site.Telephone?.Valeur,
        site.ResponsableId,
        site.Actif,
        site.Horaires.Select(h => new HoraireDto(h.Jour, h.Ouverture, h.Fermeture)).ToList(),
        site.Position is { } p ? new PositionDto(p.Latitude, p.Longitude) : null,
        site.Pays);
}

/// <summary>
/// La liste des sites, pour les choix à l'écran (enregistrer un apprenant, filtrer une recherche) et l'onglet Sites.
/// Une secrétaire ou un enseignant ne voit que son propre site. Les sites fermés y figurent : leurs données restent consultables.
/// </summary>
public sealed class ListerSites(ISiteDepot sites, IPerimetreUtilisateur perimetre)
{
    public async Task<IReadOnlyList<SiteDto>> ExecuterAsync(CancellationToken ct = default)
    {
        IReadOnlyList<Site> tous = await sites.ListerAsync(ct);

        return tous.Where(s => perimetre.Autorise(s.Id)).Select(SiteDto.Depuis).ToList();
    }
}

/// <summary>Les horaires reçus de l'écran, vérifiés par le domaine (fermeture après ouverture).</summary>
internal static class Horaires
{
    public static IReadOnlyList<HoraireOuverture> Depuis(IReadOnlyList<HoraireDto>? horaires) =>
        (horaires ?? []).Select(h => HoraireOuverture.Creer(h.Jour, h.Ouverture, h.Fermeture)).ToList();
}
