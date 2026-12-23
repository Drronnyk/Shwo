using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Documents;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Documents;

public sealed record CreerDocumentCommande(string Titre, Guid? LangueId, Niveau? Niveau, decimal Prix);

/// <summary>Le directeur ajoute un document au catalogue : il est en vente dès sa création, sans stock.</summary>
public sealed class CreerDocument(IDocumentDepot documents, ILangueDepot langues, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<DocumentDto>> ExecuterAsync(CreerDocumentCommande commande, CancellationToken ct = default)
    {
        if (await VerificationDocument.RefusAsync(documents, langues, commande.Titre, commande.LangueId, null, ct) is Erreur refus)
        {
            return refus;
        }

        Document document = Document.Creer(commande.Titre, commande.LangueId, commande.Niveau, Montant.Creer(commande.Prix));
        documents.Ajouter(document);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<DocumentDto>.Succes(DocumentDto.Depuis(document));
    }
}

public sealed record ModifierDocumentCommande(Guid DocumentId, string Titre, Guid? LangueId, Niveau? Niveau, decimal Prix);

/// <summary>Le directeur corrige un document. Le stock ne bouge pas ; le nouveau prix vaut pour les ventes à venir.</summary>
public sealed class ModifierDocument(IDocumentDepot documents, ILangueDepot langues, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<DocumentDto>> ExecuterAsync(ModifierDocumentCommande commande, CancellationToken ct = default)
    {
        Document? document = await documents.TrouverAsync(commande.DocumentId, ct);
        if (document is null)
        {
            return Erreur.Introuvable("Le document");
        }

        if (await VerificationDocument.RefusAsync(documents, langues, commande.Titre, commande.LangueId, document.Id, ct) is Erreur refus)
        {
            return refus;
        }

        document.Modifier(commande.Titre, commande.LangueId, commande.Niveau, Montant.Creer(commande.Prix));
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<DocumentDto>.Succes(DocumentDto.Depuis(document));
    }
}

/// <summary>
/// « Retirer du catalogue » ou « Remettre en vente ». On ne supprime jamais un document :
/// son titre doit rester lisible dans l'historique du stock et sur les reçus.
/// </summary>
public sealed class ChangerCatalogueDocument(IDocumentDepot documents, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<DocumentDto>> ExecuterAsync(Guid id, bool actif, CancellationToken ct = default)
    {
        Document? document = await documents.TrouverAsync(id, ct);
        if (document is null)
        {
            return Erreur.Introuvable("Le document");
        }

        if (document.Actif == actif)
        {
            return Erreur.Conflit(actif
                ? $"« {document.Titre} » est déjà en vente."
                : $"« {document.Titre} » est déjà retiré du catalogue.");
        }

        if (actif)
        {
            document.Remettre();
        }
        else
        {
            document.Retirer();
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<DocumentDto>.Succes(DocumentDto.Depuis(document));
    }
}

/// <summary>
/// Le catalogue, documents en vente d'abord, puis par titre. La secrétaire ne voit que le stock de son site.
/// </summary>
public sealed class ListerDocuments(IDocumentDepot documents, IPerimetreUtilisateur perimetre)
{
    public async Task<IReadOnlyList<DocumentDto>> ExecuterAsync(CancellationToken ct = default) =>
        (await documents.ListerAsync(ct))
            .OrderByDescending(d => d.Actif)
            .ThenBy(d => d.Titre, StringComparer.CurrentCultureIgnoreCase)
            .Select(d => DocumentDto.Depuis(d, perimetre.SiteImpose))
            .ToList();
}

internal static class VerificationDocument
{
    /// <summary>La langue doit exister, et le titre ne pas être déjà pris par un autre document.</summary>
    public static async Task<Erreur?> RefusAsync(
        IDocumentDepot documents, ILangueDepot langues, string titre, Guid? langueId, Guid? sauf, CancellationToken ct)
    {
        if (langueId is Guid id && id != Guid.Empty && await langues.TrouverAsync(id, ct) is null)
        {
            return Erreur.Introuvable("La langue");
        }

        if (!string.IsNullOrWhiteSpace(titre) && await documents.TitreExisteAsync(titre.Trim(), sauf, ct))
        {
            return Erreur.Conflit($"Un document s'appelle déjà « {titre.Trim()} ».");
        }

        return null;
    }
}
