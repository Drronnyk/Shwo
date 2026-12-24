using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Relances;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Centres;

/// <summary>Ce que l'onglet Paramètres affiche, et ce que les reçus impriment en tête.</summary>
/// <param name="ALogo">Faux : les reçus portent le logo de Shwo.</param>
/// <param name="LogoModifieLe">Le moment du dernier import : le front s'en sert pour rafraîchir l'image.</param>
/// <param name="MessageRelance">Le texte des relances : celui du centre, ou celui de Shwo tant qu'il n'en a pas.</param>
/// <param name="ModesPaiement">Les moyens de paiement proposés au guichet.</param>
public sealed record CentreDto(
    Guid Id,
    string Nom,
    string? Adresse,
    string? Telephone,
    string? Email,
    string? MentionsRecu,
    bool ALogo,
    DateTimeOffset? LogoModifieLe,
    IReadOnlyList<ModePaiement> ModesPaiement,
    string? NumeroAgrement,
    string? NumeroContribuable,
    StyleRecu StyleRecu,
    string MessageRelance)
{
    public static CentreDto Depuis(Centre centre) => new(
        centre.Id,
        centre.Nom,
        centre.Adresse,
        centre.Telephone?.Valeur,
        centre.Email,
        centre.MentionsRecu,
        centre.Logo is not null,
        centre.LogoModifieLe,
        centre.ModesPaiement,
        centre.NumeroAgrement,
        centre.NumeroContribuable,
        centre.StyleRecu,
        TexteRelance.Du(centre));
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

/// <summary>Les numéros officiels du centre. Un champ vide efface l'ancienne valeur.</summary>
public sealed record ModifierMentionsLegalesCommande(string? NumeroAgrement, string? NumeroContribuable);

/// <summary>Le directeur renseigne le numéro d'agrément et le numéro de contribuable, imprimés sur les documents.</summary>
public sealed class ModifierMentionsLegales(ICentreDepot centres, ICentreCourant courant, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CentreDto>> ExecuterAsync(ModifierMentionsLegalesCommande commande, CancellationToken ct = default)
    {
        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        try
        {
            centre.ModifierMentionsLegales(commande.NumeroAgrement, commande.NumeroContribuable);
        }
        catch (ArgumentException erreur)
        {
            return Erreur.Invalide(ModifierCentre.SansNomDeParametre(erreur));
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CentreDto>.Succes(CentreDto.Depuis(centre));
    }
}

/// <param name="Message">Vide : le centre reprend le texte de Shwo.</param>
public sealed record ModifierMessageRelanceCommande(string? Message);

/// <summary>Le directeur rédige le texte proposé à chaque relance.</summary>
public sealed class ModifierMessageRelance(ICentreDepot centres, ICentreCourant courant, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CentreDto>> ExecuterAsync(ModifierMessageRelanceCommande commande, CancellationToken ct = default)
    {
        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        try
        {
            centre.ModifierMessageRelance(commande.Message);
        }
        catch (ArgumentException erreur)
        {
            return Erreur.Invalide(ModifierCentre.SansNomDeParametre(erreur));
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CentreDto>.Succes(CentreDto.Depuis(centre));
    }
}

public sealed record ChoisirStyleRecuCommande(StyleRecu Style);

/// <summary>Le directeur choisit la mise en page des reçus de son centre.</summary>
public sealed class ChoisirStyleRecu(ICentreDepot centres, ICentreCourant courant, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CentreDto>> ExecuterAsync(ChoisirStyleRecuCommande commande, CancellationToken ct = default)
    {
        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        try
        {
            centre.ChoisirStyleRecu(commande.Style);
        }
        catch (ArgumentException erreur)
        {
            return Erreur.Invalide(ModifierCentre.SansNomDeParametre(erreur));
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CentreDto>.Succes(CentreDto.Depuis(centre));
    }
}

/// <summary>La liste complète des moyens à garder : ceux qui n'y sont pas ne se proposent plus au guichet.</summary>
public sealed record ChoisirModesPaiementCommande(IReadOnlyList<ModePaiement> Modes);

/// <summary>Le directeur active ou désactive les moyens de paiement de son centre.</summary>
public sealed class ChoisirModesPaiement(ICentreDepot centres, ICentreCourant courant, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CentreDto>> ExecuterAsync(ChoisirModesPaiementCommande commande, CancellationToken ct = default)
    {
        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        try
        {
            centre.ChoisirModesPaiement(commande.Modes);
        }
        catch (ArgumentException erreur)
        {
            return Erreur.Invalide(ModifierCentre.SansNomDeParametre(erreur));
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CentreDto>.Succes(CentreDto.Depuis(centre));
    }
}

/// <summary>
/// La règle commune aux paiements et aux ventes : on n'encaisse que par un moyen activé dans les Paramètres.
/// Le guichet ne propose déjà que ceux-là ; ce contrôle couvre l'écran resté ouvert pendant que le directeur change le réglage.
/// </summary>
internal static class MoyenDePaiement
{
    public static async Task<Erreur?> RefusAsync(ICentreDepot centres, ICentreCourant courant, ModePaiement mode, CancellationToken ct) =>
        await CentreDeLaPersonne.TrouverAsync(centres, courant, ct) is Centre centre && Enum.IsDefined(mode) && !centre.Accepte(mode)
            ? Erreur.Conflit("Ce moyen de paiement est désactivé dans les paramètres du centre. Choisissez-en un autre.")
            : null;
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
