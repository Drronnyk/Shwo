using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Referentiel;

/// <param name="LivresCompris">
/// Les documents donnés à chaque inscrit sans supplément. Null dans une commande : ceux du niveau ne changent pas.
/// </param>
public sealed record NiveauLangueDto(
    Niveau Niveau, int DureeSemaines, string? Description = null, IReadOnlyList<Guid>? LivresCompris = null);

/// <summary>Une langue, telle que tout le personnel la voit : ses informations, ses niveaux et ses sites.</summary>
public sealed record LangueDto(
    Guid Id,
    string Nom,
    string Code,
    string Drapeau,
    string Couleur,
    string? Description,
    decimal FraisInscription,
    IReadOnlyList<NiveauLangueDto> Niveaux,
    IReadOnlyList<Guid> SitesActifs)
{
    public static LangueDto Depuis(Langue langue) => new(
        langue.Id,
        langue.Nom,
        langue.Code,
        langue.Drapeau,
        langue.Couleur,
        langue.Description,
        langue.FraisInscription.Valeur,
        langue.Niveaux.Select(n => new NiveauLangueDto(n.Niveau, n.DureeSemaines, n.Description, n.LivresCompris)).ToList(),
        langue.SitesActifs.ToList());
}

/// <param name="Drapeau">Facultatif : par défaut, le pays du code (« en » donne « gb »).</param>
/// <param name="Couleur">Facultative : par défaut, le violet de Shwo.</param>
/// <param name="FraisInscription">Facultatifs : aucuns par défaut. Payés une fois, au début de chaque inscription.</param>
/// <param name="Niveaux">Facultatifs : les niveaux proposés et leur durée. Ils se règlent aussi plus tard.</param>
/// <param name="Sites">Les sites où la langue est ouverte dès sa création : celui où le directeur travaille.</param>
public sealed record CreerLangueCommande(
    string Nom,
    string Code,
    string? Drapeau = null,
    string? Couleur = null,
    string? Description = null,
    decimal? FraisInscription = null,
    IReadOnlyList<NiveauLangueDto>? Niveaux = null,
    IReadOnlyList<Guid>? Sites = null);

/// <summary>
/// US-02 : le directeur ajoute une langue enseignée, pour tout le centre.
/// Deux langues ne peuvent pas avoir le même code. Elle est ouverte sur les sites donnés (le site où il travaille),
/// et il l'ouvre ensuite ailleurs d'un clic.
/// </summary>
public sealed class CreerLangue(ILangueDepot langues, ISiteDepot sites, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerLangueCommande commande, CancellationToken ct = default)
    {
        Langue langue = Langue.Creer(
            commande.Nom,
            commande.Code,
            commande.Drapeau,
            commande.Couleur,
            commande.Description,
            Montant.Creer(commande.FraisInscription ?? 0m));

        if (commande.Niveaux is { Count: > 0 } niveaux)
        {
            langue.DefinirNiveaux(niveaux.Select(n => (n.Niveau, n.DureeSemaines, n.Description)));
        }

        if (commande.Sites is { Count: > 0 } ouvertures)
        {
            HashSet<Guid> sitesConnus = (await sites.ListerAsync(ct)).Select(s => s.Id).ToHashSet();
            if (ouvertures.Any(id => !sitesConnus.Contains(id)))
            {
                return Erreur.Introuvable("Le site");
            }

            foreach (Guid siteId in ouvertures)
            {
                langue.ActiverSur(siteId);
            }
        }

        if (await langues.CodeExisteAsync(langue.Code, ct))
        {
            return Erreur.Conflit($"Une langue avec le code « {langue.Code} » existe déjà.");
        }

        langues.Ajouter(langue);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(langue.Id);
    }
}

public sealed record ModifierLangueCommande(
    Guid LangueId,
    string Nom,
    string? Drapeau,
    string? Couleur,
    string? Description,
    decimal FraisInscription);

/// <summary>
/// US-02 : le directeur corrige les informations d'une langue. Le code ISO ne change pas.
/// Les frais d'inscription valent pour les prochaines inscriptions seulement.
/// </summary>
public sealed class ModifierLangue(ILangueDepot langues, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<LangueDto>> ExecuterAsync(ModifierLangueCommande commande, CancellationToken ct = default)
    {
        Langue? langue = await langues.TrouverAsync(commande.LangueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        langue.Modifier(commande.Nom, commande.Drapeau, commande.Couleur, commande.Description, Montant.Creer(commande.FraisInscription));
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<LangueDto>.Succes(LangueDto.Depuis(langue));
    }
}

public sealed record DefinirNiveauxLangueCommande(Guid LangueId, IReadOnlyList<NiveauLangueDto> Niveaux);

/// <summary>
/// Le directeur choisit les niveaux CECRL proposés et leur durée en semaines.
/// Retirer un niveau ne touche pas les inscriptions en cours : il n'est simplement plus proposé.
/// Les livres compris valent, comme les prix, pour les prochaines inscriptions seulement.
/// </summary>
public sealed class DefinirNiveauxLangue(ILangueDepot langues, IDocumentDepot documents, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<LangueDto>> ExecuterAsync(DefinirNiveauxLangueCommande commande, CancellationToken ct = default)
    {
        Langue? langue = await langues.TrouverAsync(commande.LangueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        HashSet<Guid> demandes = commande.Niveaux.SelectMany(n => n.LivresCompris ?? []).ToHashSet();
        if (demandes.Count > 0)
        {
            demandes.ExceptWith((await documents.ListerAsync(ct)).Select(d => d.Id));
            if (demandes.Count > 0)
            {
                return Erreur.Introuvable("Le livre compris");
            }
        }

        langue.DefinirNiveaux(commande.Niveaux
            .Select(n => (n.Niveau, n.DureeSemaines, n.Description, n.LivresCompris ?? langue.LivresCompris(n.Niveau)))
            .ToList());
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<LangueDto>.Succes(LangueDto.Depuis(langue));
    }
}

public sealed record ChangerOuvertureLangueCommande(Guid LangueId, Guid SiteId, bool Ouverte);

/// <summary>
/// Le directeur ouvre ou ferme une langue sur un site. Fermer empêche les nouvelles inscriptions,
/// sans toucher celles en cours.
/// </summary>
public sealed class ChangerOuvertureLangue(ILangueDepot langues, ISiteDepot sites, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<LangueDto>> ExecuterAsync(ChangerOuvertureLangueCommande commande, CancellationToken ct = default)
    {
        Langue? langue = await langues.TrouverAsync(commande.LangueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        if (await sites.TrouverAsync(commande.SiteId, ct) is null)
        {
            return Erreur.Introuvable("Le site");
        }

        if (commande.Ouverte)
        {
            langue.ActiverSur(commande.SiteId);
        }
        else
        {
            langue.DesactiverSur(commande.SiteId);
        }

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<LangueDto>.Succes(LangueDto.Depuis(langue));
    }
}

public sealed class ListerLangues(ILangueDepot langues)
{
    public async Task<IReadOnlyList<LangueDto>> ExecuterAsync(CancellationToken ct = default) =>
        (await langues.ListerAsync(ct)).Select(LangueDto.Depuis).ToList();
}
