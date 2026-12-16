using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Centres;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Centres;

/// <summary>Ce que l'onglet Paramètres affiche, et ce que les reçus impriment en tête.</summary>
/// <param name="ALogo">Faux : les reçus portent le logo de Shwo.</param>
/// <param name="LogoModifieLe">Le moment du dernier import : le front s'en sert pour rafraîchir l'image.</param>
public sealed record CentreDto(
    Guid Id,
    string Nom,
    string? Adresse,
    string? Telephone,
    string? Email,
    string? MentionsRecu,
    bool ALogo,
    DateTimeOffset? LogoModifieLe)
{
    public static CentreDto Depuis(Centre centre) => new(
        centre.Id,
        centre.Nom,
        centre.Adresse,
        centre.Telephone?.Valeur,
        centre.Email,
        centre.MentionsRecu,
        centre.Logo is not null,
        centre.LogoModifieLe);
}

/// <summary>Un champ vide efface l'ancienne valeur ; seul le nom est obligatoire.</summary>
public sealed record ModifierCentreCommande(string Nom, string? Adresse, string? Telephone, string? Email, string? MentionsRecu);

public sealed record LogoDto(byte[] Contenu, string TypeMime);

/// <summary>Le centre de la personne connectée. Chacun ne lit et ne règle que le sien.</summary>
internal static class CentreDeLaPersonne
{
    public static async Task<Centre?> TrouverAsync(ICentreDepot centres, ICentreCourant courant, CancellationToken ct) =>
        courant.CentreId is Guid id ? await centres.TrouverAsync(id, ct) : null;
}

/// <summary>Les paramètres du centre : tout le personnel les lit, pour les reçus notamment.</summary>
public sealed class ObtenirCentre(ICentreDepot centres, ICentreCourant courant)
{
    public async Task<Resultat<CentreDto>> ExecuterAsync(CancellationToken ct = default) =>
        await CentreDeLaPersonne.TrouverAsync(centres, courant, ct) is Centre centre
            ? Resultat<CentreDto>.Succes(CentreDto.Depuis(centre))
            : Erreur.Introuvable("Le centre");
}

/// <summary>Le directeur corrige le nom, les coordonnées et les mentions imprimées sur les reçus.</summary>
public sealed class ModifierCentre(ICentreDepot centres, ICentreCourant courant, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CentreDto>> ExecuterAsync(ModifierCentreCommande commande, CancellationToken ct = default)
    {
        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        try
        {
            Telephone? telephone = string.IsNullOrWhiteSpace(commande.Telephone) ? null : Telephone.Creer(commande.Telephone);
            centre.ModifierInformations(commande.Nom, commande.Adresse, telephone, commande.Email, commande.MentionsRecu);
        }
        catch (ArgumentException erreur)
        {
            return Erreur.Invalide(SansNomDeParametre(erreur));
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CentreDto>.Succes(CentreDto.Depuis(centre));
    }

    internal static string SansNomDeParametre(ArgumentException erreur) =>
        erreur.ParamName is null ? erreur.Message : erreur.Message.Replace($" (Parameter '{erreur.ParamName}')", string.Empty, StringComparison.Ordinal);
}

/// <summary>Le directeur importe le logo de son centre, qui remplace celui de Shwo sur les reçus.</summary>
public sealed class DefinirLogoCentre(ICentreDepot centres, ICentreCourant courant, IUniteDeTravail uniteDeTravail, TimeProvider horloge)
{
    public async Task<Resultat<CentreDto>> ExecuterAsync(byte[] contenu, CancellationToken ct = default)
    {
        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        Logo logo;
        try
        {
            logo = Logo.Creer(contenu);
        }
        catch (ArgumentException erreur)
        {
            return Erreur.Invalide(ModifierCentre.SansNomDeParametre(erreur));
        }

        centre.DefinirLogo(logo, horloge.GetUtcNow());
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CentreDto>.Succes(CentreDto.Depuis(centre));
    }
}

/// <summary>Le directeur retire le logo : les reçus reprennent celui de Shwo.</summary>
public sealed class RetirerLogoCentre(ICentreDepot centres, ICentreCourant courant, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CentreDto>> ExecuterAsync(CancellationToken ct = default)
    {
        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        centre.RetirerLogo();
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CentreDto>.Succes(CentreDto.Depuis(centre));
    }
}

/// <summary>L'image du logo, pour l'en-tête des reçus et l'onglet Paramètres.</summary>
public sealed class ObtenirLogoCentre(ICentreDepot centres, ICentreCourant courant)
{
    public async Task<Resultat<LogoDto>> ExecuterAsync(CancellationToken ct = default) =>
        await CentreDeLaPersonne.TrouverAsync(centres, courant, ct) is { Logo: Logo logo }
            ? Resultat<LogoDto>.Succes(new LogoDto(logo.Contenu, logo.TypeMime))
            : Erreur.Introuvable("Le logo");
}
