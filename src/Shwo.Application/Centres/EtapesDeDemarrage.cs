using Shwo.Application.Abstractions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Centres;

/// <param name="Site">Le centre a au moins un site.</param>
/// <param name="LanguesEtPrix">Une langue est ouverte sur un site, avec au moins un niveau qui y a un prix.</param>
/// <param name="Creneaux">Une plage horaire est réglée.</param>
/// <param name="Session">Une première session a été ouverte, même finie depuis.</param>
/// <param name="Equipe">Une autre personne que la direction est enregistrée.</param>
public sealed record EtapesDeDemarrageDto(bool Site, bool LanguesEtPrix, bool Creneaux, bool Session, bool Equipe);

/// <summary>
/// Ce qu'il reste à régler avant qu'un nouveau centre puisse inscrire, dans l'ordre où il faut le faire.
/// Tout se déduit de ce qui est enregistré : rien à cocher à la main, et une étape défaite redevient à faire.
/// </summary>
public sealed class EtapesDeDemarrage(
    ISiteDepot sites,
    ILangueDepot langues,
    ITarifDepot tarifs,
    ICreneauDepot creneaux,
    ISessionDepot sessions,
    IMembrePersonnelDepot membres)
{
    public async Task<EtapesDeDemarrageDto> ExecuterAsync(CancellationToken ct = default)
    {
        Dictionary<Guid, Langue> parId = (await langues.ListerAsync(ct)).ToDictionary(l => l.Id);

        return new EtapesDeDemarrageDto(
            (await sites.ListerAsync(ct)).Count > 0,
            (await tarifs.ListerAsync(ct)).Any(t =>
                parId.TryGetValue(t.LangueId, out Langue? langue)
                && langue.EstActiveSur(t.SiteId)
                && langue.Niveaux.Any(n => n.Niveau == t.Niveau)),
            (await creneaux.ListerAsync(ct)).Any(c => c.Actif),
            (await sessions.ListerAsync(null, null, ct)).Count > 0,
            (await membres.ListerParSiteAsync(null, ct)).Any(m => m.Role != RolePersonnel.Directeur));
    }
}
