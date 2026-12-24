using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Examens;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Examens;

public sealed record ExamenDto(Guid Id, string Nom, string? Organisme, Guid LangueId, Niveau Niveau, bool Actif, DateTimeOffset? PhotoModifieeLe)
{
    public static ExamenDto Depuis(Examen e) => new(e.Id, e.Nom, e.Organisme, e.LangueId, e.Niveau, e.Actif, e.PhotoModifieeLe);
}

public sealed record CreerExamenCommande(string Nom, string? Organisme, Guid LangueId, Niveau Niveau);

/// <summary>Le directeur ajoute un examen au catalogue : on peut tout de suite créer des sessions qui le préparent.</summary>
public sealed class CreerExamen(IExamenDepot examens, ILangueDepot langues, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<ExamenDto>> ExecuterAsync(CreerExamenCommande commande, CancellationToken ct = default)
    {
        if (await langues.TrouverAsync(commande.LangueId, ct) is null)
        {
            return Erreur.Introuvable("La langue");
        }

        Examen examen = Examen.Creer(commande.Nom, commande.Organisme, commande.LangueId, commande.Niveau);
        if (await examens.ExisteAsync(examen.Nom, examen.LangueId, examen.Niveau, null, ct))
        {
            return DejaCree(examen.Nom, examen.Niveau);
        }

        examens.Ajouter(examen);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<ExamenDto>.Succes(ExamenDto.Depuis(examen));
    }

    internal static Erreur DejaCree(string nom, Niveau niveau) =>
        Erreur.Conflit($"« {nom} » existe déjà au niveau {niveau} dans cette langue.");
}

public sealed record ModifierExamenCommande(Guid ExamenId, string Nom, string? Organisme);

/// <summary>Corrige le nom ou l'organisme. Les inscriptions et reçus déjà faits gardent l'ancien nom.</summary>
public sealed class ModifierExamen(IExamenDepot examens, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<ExamenDto>> ExecuterAsync(ModifierExamenCommande commande, CancellationToken ct = default)
    {
        Examen? examen = await examens.TrouverAsync(commande.ExamenId, ct);
        if (examen is null)
        {
            return Erreur.Introuvable("L'examen");
        }

        if (!string.IsNullOrWhiteSpace(commande.Nom)
            && await examens.ExisteAsync(commande.Nom, examen.LangueId, examen.Niveau, examen.Id, ct))
        {
            return CreerExamen.DejaCree(commande.Nom.Trim(), examen.Niveau);
        }

        examen.Modifier(commande.Nom, commande.Organisme);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<ExamenDto>.Succes(ExamenDto.Depuis(examen));
    }
}

/// <summary>« Retirer du catalogue » ou « Remettre au catalogue ». Les sessions déjà créées continuent.</summary>
public sealed class ChangerCatalogueExamen(IExamenDepot examens, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<ExamenDto>> ExecuterAsync(Guid id, bool actif, CancellationToken ct = default)
    {
        Examen? examen = await examens.TrouverAsync(id, ct);
        if (examen is null)
        {
            return Erreur.Introuvable("L'examen");
        }

        if (actif)
        {
            examen.Remettre();
        }
        else
        {
            examen.Retirer();
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<ExamenDto>.Succes(ExamenDto.Depuis(examen));
    }
}

/// <summary>Le catalogue : les examens proposés d'abord, puis par nom et par niveau.</summary>
public sealed class ListerExamens(IExamenDepot examens)
{
    public async Task<IReadOnlyList<ExamenDto>> ExecuterAsync(CancellationToken ct = default) =>
        (await examens.ListerAsync(ct))
            .OrderByDescending(e => e.Actif)
            .ThenBy(e => e.Nom, Recherche.OrdreAlphabetique)
            .ThenBy(e => e.Niveau)
            .Select(ExamenDto.Depuis)
            .ToList();
}
