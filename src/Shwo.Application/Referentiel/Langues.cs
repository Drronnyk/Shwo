using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Referentiel;

public sealed record NiveauLangueDto(Niveau Niveau, int DureeSemaines);

/// <summary>Une langue, telle que tout le personnel la voit : ses informations, ses niveaux et ses sites.</summary>
public sealed record LangueDto(
    Guid Id,
    string Nom,
    string Code,
    string Drapeau,
    string Couleur,
    string? Description,
    int NombreEcheances,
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
        langue.NombreEcheances,
        langue.Niveaux.Select(n => new NiveauLangueDto(n.Niveau, n.DureeSemaines)).ToList(),
        langue.SitesActifs.ToList());
}

/// <param name="Drapeau">Facultatif : par défaut, le pays du code (« en » donne « gb »).</param>
/// <param name="Couleur">Facultative : par défaut, le violet de Shwo.</param>
/// <param name="NombreEcheances">Facultatif : 3 par défaut.</param>
/// <param name="Niveaux">Facultatifs : les niveaux proposés et leur durée. Ils se règlent aussi plus tard.</param>
public sealed record CreerLangueCommande(
    string Nom,
    string Code,
    string? Drapeau = null,
    string? Couleur = null,
    string? Description = null,
    int? NombreEcheances = null,
    IReadOnlyList<NiveauLangueDto>? Niveaux = null);

/// <summary>
/// US-02 : le directeur ajoute une langue enseignée, pour tout le centre.
/// Deux langues ne peuvent pas avoir le même code. Elle n'est ouverte sur aucun site tant qu'il ne l'active pas.
/// </summary>
public sealed class CreerLangue(ILangueDepot langues, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerLangueCommande commande, CancellationToken ct = default)
    {
        Langue langue = Langue.Creer(
            commande.Nom,
            commande.Code,
            commande.Drapeau,
            commande.Couleur,
            commande.Description,
            commande.NombreEcheances ?? Langue.EcheancesParDefaut);

        if (commande.Niveaux is { Count: > 0 } niveaux)
        {
            langue.DefinirNiveaux(niveaux.Select(n => (n.Niveau, n.DureeSemaines)));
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
    int NombreEcheances);

/// <summary>
/// US-02 : le directeur corrige les informations d'une langue. Le code ISO ne change pas.
/// Le nombre d'échéances vaut pour les prochaines inscriptions seulement.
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

        langue.Modifier(commande.Nom, commande.Drapeau, commande.Couleur, commande.Description, commande.NombreEcheances);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<LangueDto>.Succes(LangueDto.Depuis(langue));
    }
}

public sealed record DefinirNiveauxLangueCommande(Guid LangueId, IReadOnlyList<NiveauLangueDto> Niveaux);

/// <summary>
/// Le directeur choisit les niveaux CECRL proposés et leur durée en semaines.
/// Retirer un niveau ne touche pas les inscriptions en cours : il n'est simplement plus proposé.
/// </summary>
public sealed class DefinirNiveauxLangue(ILangueDepot langues, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<LangueDto>> ExecuterAsync(DefinirNiveauxLangueCommande commande, CancellationToken ct = default)
    {
        Langue? langue = await langues.TrouverAsync(commande.LangueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        langue.DefinirNiveaux(commande.Niveaux.Select(n => (n.Niveau, n.DureeSemaines)));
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
