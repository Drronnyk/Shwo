using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Inscriptions;

/// <summary>
/// La secrétaire remet à l'apprenant un livre compris dans ses frais : rien à payer, donc ni vente ni reçu, mais un
/// exemplaire sort du stock du site dans le même enregistrement.
/// </summary>
/// <remarks>
/// Un livre promis se remet même s'il a été retiré du catalogue ou si le cours est fini : l'apprenant l'a payé avec ses frais.
/// Deux guichets qui le remettent en même temps touchent la même ligne de stock : le second est refusé.
/// </remarks>
public sealed class RemettreLivreCompris(
    IInscriptionDepot inscriptions,
    IDocumentDepot documents,
    ISiteDepot sites,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<InscriptionDto>> ExecuterAsync(Guid inscriptionId, Guid livreId, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(inscriptionId, ct);
        if (inscription is null || !perimetre.Autorise(inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        LivreCompris? livre = inscription.LivresCompris.SingleOrDefault(l => l.Id == livreId);
        if (livre is null)
        {
            return Erreur.Introuvable("Le livre");
        }

        // Un document ne se supprime pas (clé étrangère) : il est toujours là.
        Document document = (await documents.TrouverAsync(livre.DocumentId, ct))!;
        if (livre.RemisLe is null && document.QuantiteEnStock(inscription.SiteId) == 0)
        {
            string site = (await sites.TrouverAsync(inscription.SiteId, ct))!.Nom;
            return Erreur.Conflit($"Il n'y a plus aucun exemplaire de « {document.Titre} » à {site}.");
        }

        inscription.RemettreLivre(livre.Id, horloge.AujourdHui());
        document.SortirLivreCompris(inscription.SiteId, livre.Id, horloge.GetUtcNow());
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(inscription, horloge.AujourdHui()));
    }
}

/// <summary>Une remise cochée par erreur, ou un livre rendu : il redevient « à remettre » et l'exemplaire revient en stock.</summary>
public sealed class AnnulerRemiseLivre(
    IInscriptionDepot inscriptions,
    IDocumentDepot documents,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<InscriptionDto>> ExecuterAsync(Guid inscriptionId, Guid livreId, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(inscriptionId, ct);
        if (inscription is null || !perimetre.Autorise(inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        if (inscription.LivresCompris.All(l => l.Id != livreId))
        {
            return Erreur.Introuvable("Le livre");
        }

        LivreCompris livre = inscription.AnnulerRemiseLivre(livreId);
        Document document = (await documents.TrouverAsync(livre.DocumentId, ct))!;
        document.ReprendreLivreCompris(inscription.SiteId, livre.Id, horloge.GetUtcNow());
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(inscription, horloge.AujourdHui()));
    }
}
