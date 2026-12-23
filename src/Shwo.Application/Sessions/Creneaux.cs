using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Sessions;

namespace Shwo.Application.Sessions;

public sealed record CreneauDto(Guid Id, string Nom, TimeOnly HeureDebut, TimeOnly HeureFin, bool Actif)
{
    public static CreneauDto Depuis(Creneau c) => new(c.Id, c.Nom, c.HeureDebut, c.HeureFin, c.Actif);
}

public sealed record SaisieCreneau(string Nom, TimeOnly HeureDebut, TimeOnly HeureFin);

/// <summary>Paramètres, onglet Créneaux : le directeur crée ses moments de cours (« Matin, 8 h – 10 h 30 »).</summary>
public sealed class CreerCreneau(ICreneauDepot creneaux, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CreneauDto>> ExecuterAsync(SaisieCreneau saisie, CancellationToken ct = default)
    {
        Creneau creneau = Creneau.Creer(saisie.Nom, saisie.HeureDebut, saisie.HeureFin);
        if (await creneaux.NomExisteAsync(creneau.Nom, null, ct))
        {
            return DejaPris(creneau.Nom);
        }

        creneaux.Ajouter(creneau);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CreneauDto>.Succes(CreneauDto.Depuis(creneau));
    }

    internal static Erreur DejaPris(string nom) => Erreur.Conflit($"Un créneau s'appelle déjà « {nom} ».");
}

/// <summary>Change le nom ou les heures : toutes les sessions qui utilisent ce créneau suivent.</summary>
public sealed class ModifierCreneau(ICreneauDepot creneaux, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CreneauDto>> ExecuterAsync(Guid id, SaisieCreneau saisie, CancellationToken ct = default)
    {
        Creneau? creneau = await creneaux.TrouverAsync(id, ct);
        if (creneau is null)
        {
            return Erreur.Introuvable("Le créneau");
        }

        if (!string.IsNullOrWhiteSpace(saisie.Nom) && await creneaux.NomExisteAsync(saisie.Nom, id, ct))
        {
            return CreerCreneau.DejaPris(saisie.Nom.Trim());
        }

        creneau.Modifier(saisie.Nom, saisie.HeureDebut, saisie.HeureFin);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CreneauDto>.Succes(CreneauDto.Depuis(creneau));
    }
}

/// <summary>Retire un créneau des choix, ou l'y remet. Les sessions qui l'utilisent le gardent.</summary>
public sealed class ChangerEtatCreneau(ICreneauDepot creneaux, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<CreneauDto>> ExecuterAsync(Guid id, bool actif, CancellationToken ct = default)
    {
        Creneau? creneau = await creneaux.TrouverAsync(id, ct);
        if (creneau is null)
        {
            return Erreur.Introuvable("Le créneau");
        }

        if (actif)
        {
            creneau.Remettre();
        }
        else
        {
            creneau.Retirer();
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<CreneauDto>.Succes(CreneauDto.Depuis(creneau));
    }
}

/// <summary>Les créneaux dans l'ordre de la journée, les retirés compris (en dernier).</summary>
public sealed class ListerCreneaux(ICreneauDepot creneaux)
{
    public async Task<IReadOnlyList<CreneauDto>> ExecuterAsync(CancellationToken ct = default) =>
        (await creneaux.ListerAsync(ct))
            .OrderByDescending(c => c.Actif)
            .ThenBy(c => c.HeureDebut)
            .ThenBy(c => c.HeureFin)
            .Select(CreneauDto.Depuis)
            .ToList();
}
