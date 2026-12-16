using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Sites;

/// <summary>Toutes les informations du site : ce qui n'est pas envoyé est effacé (adresse, téléphone, responsable, horaires).</summary>
public sealed record ModifierSiteCommande(
    Guid SiteId,
    string Nom,
    string Ville,
    string? Adresse = null,
    string? Telephone = null,
    Guid? ResponsableId = null,
    IReadOnlyList<HoraireDto>? Horaires = null);

/// <summary>
/// US-01 : le directeur corrige les informations d'un site. Le nom reste unique ; le responsable est un membre
/// actif du personnel, rattaché à ce site (ou un directeur, qui travaille sur tous les sites).
/// </summary>
public sealed class ModifierSite(ISiteDepot sites, IMembrePersonnelDepot membres, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<SiteDto>> ExecuterAsync(ModifierSiteCommande commande, CancellationToken ct = default)
    {
        Site? site = await sites.TrouverAsync(commande.SiteId, ct);
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        // On vérifie le doublon avant de toucher au site. Garder son propre nom,
        // ou n'en changer que les majuscules, n'est pas un doublon.
        string nouveauNom = commande.Nom?.Trim() ?? string.Empty;
        bool nomChange = !string.Equals(nouveauNom, site.Nom, StringComparison.OrdinalIgnoreCase);
        if (nomChange && await sites.NomExisteAsync(nouveauNom, ct))
        {
            return Erreur.Conflit($"Un site nommé « {nouveauNom} » existe déjà.");
        }

        if (commande.ResponsableId is Guid responsableId && await ResponsableRefuseAsync(responsableId, site, ct) is Erreur refus)
        {
            return refus;
        }

        // Tout ce qui peut échouer (téléphone, horaires) est lu avant la première modification du site.
        Domain.ValueObjects.Telephone? telephone = Coordonnees.Telephone(commande.Telephone);
        IReadOnlyList<HoraireOuverture> horaires = Horaires.Depuis(commande.Horaires);

        site.Modifier(commande.Nom!, commande.Ville);
        site.ModifierCoordonnees(commande.Adresse, telephone);
        site.DefinirResponsable(commande.ResponsableId);
        site.DefinirHoraires(horaires);

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<SiteDto>.Succes(SiteDto.Depuis(site));
    }

    private async Task<Erreur?> ResponsableRefuseAsync(Guid membreId, Site site, CancellationToken ct)
    {
        MembrePersonnel? membre = await membres.TrouverAsync(membreId, ct);
        if (membre is null)
        {
            return Erreur.Introuvable("Le responsable");
        }

        if (!membre.Actif)
        {
            return Erreur.Invalide($"{membre.Prenom} {membre.Nom} ne fait plus partie du personnel : choisissez un autre responsable.");
        }

        return membre.Role == RolePersonnel.Directeur || membre.SiteId == site.Id
            ? null
            : Erreur.Invalide($"{membre.Prenom} {membre.Nom} ne travaille pas sur le site {site.Nom} : le responsable doit y être rattaché.");
    }
}
