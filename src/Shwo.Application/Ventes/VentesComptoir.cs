using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Application.Documents;
using Shwo.Application.Inscriptions;
using Shwo.Application.Sites;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Ventes;

namespace Shwo.Application.Ventes;

/// <param name="ApprenantId">L'acheteur s'il est apprenant ; sinon <paramref name="ClientId"/>. L'un des deux, pas plus.</param>
public sealed record VendreAuComptoirCommande(
    Guid SiteId, Guid DocumentId, Guid? ApprenantId, Guid? ClientId, int Quantite, ModePaiement Mode, string? Reference);

/// <summary>
/// Vend un document payé comptant, sans passer par une inscription. Les exemplaires sortent du stock du site
/// dans le même enregistrement que la vente.
/// </summary>
public sealed class VendreAuComptoir(
    IVenteComptoirDepot ventes,
    IDocumentDepot documents,
    IApprenantDepot apprenants,
    IClientDepot clients,
    ISiteDepot sites,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ICentreDepot centres,
    ICentreCourant centreCourant,
    ILogger<VendreAuComptoir> journal)
{
    public async Task<Resultat<VenteEnregistree>> ExecuterAsync(VendreAuComptoirCommande commande, CancellationToken ct = default)
    {
        if (commande.ApprenantId is null == commande.ClientId is null)
        {
            return Erreur.Invalide("Choisissez à qui le document est vendu.");
        }

        Site? site = perimetre.Autorise(commande.SiteId) ? await sites.TrouverAsync(commande.SiteId, ct) : null;
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        Document? document = await documents.TrouverAsync(commande.DocumentId, ct);
        if (document is null)
        {
            return Erreur.Introuvable("Le document");
        }

        // Un acheteur d'un autre site est traité comme inexistant, comme partout ailleurs.
        Apprenant? apprenant = commande.ApprenantId is Guid apprenantId ? await apprenants.TrouverAsync(apprenantId, ct) : null;
        Client? client = commande.ClientId is Guid clientId ? await clients.TrouverAsync(clientId, ct) : null;
        if ((apprenant is null || apprenant.EstArchive || !perimetre.Autorise(apprenant.SiteId))
            && (client is null || !perimetre.Autorise(client.SiteId)))
        {
            return Erreur.Introuvable("L'acheteur");
        }

        if (SiteFerme.Refus(site, "ventes") is Erreur ferme)
        {
            return ferme;
        }

        if (await MoyenDePaiement.RefusAsync(centres, centreCourant, commande.Mode, ct) is Erreur moyenRefuse)
        {
            return moyenRefuse;
        }

        if (StockVendable.Refus(document, site, commande.Quantite) is Erreur stockRefuse)
        {
            return stockRefuse;
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        VenteComptoir vente = apprenant is not null
            ? VenteComptoir.AUnApprenant(
                apprenant, site.Id, document.Id, document.Titre, document.Prix, commande.Quantite, commande.Mode, commande.Reference, aujourdHui)
            : VenteComptoir.AUnClient(
                client!, site.Id, document.Id, document.Titre, document.Prix, commande.Quantite, commande.Mode, commande.Reference, aujourdHui);
        ventes.Ajouter(vente);
        document.Destocker(site.Id, vente.Vente.Quantite, vente.Vente.Id, horloge.GetUtcNow());

        await uniteDeTravail.SauvegarderAsync(ct);

        string numero = ObtenirRecu.FormaterNumero(vente.Vente.NumeroRecu);
        journal.LogInformation(
            "Vente au comptoir {NumeroRecu} : {Quantite} × « {Titre} », {Montant} FCFA en {Mode}",
            numero, vente.Vente.Quantite, vente.Vente.Titre, vente.Vente.Montant.Valeur, vente.Vente.Mode);

        return Resultat<VenteEnregistree>.Succes(
            new VenteEnregistree(vente.Id, numero, vente.Vente.Montant.Valeur, document.QuantiteEnStock(site.Id)));
    }
}

public sealed record AnnulerVenteComptoirCommande(Guid VenteId, string Motif);

/// <summary>Annule une vente au comptoir : elle garde son motif, et les exemplaires reviennent dans le stock de son site.</summary>
public sealed class AnnulerVenteComptoir(
    IVenteComptoirDepot ventes,
    IDocumentDepot documents,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ObtenirRecuVenteComptoir obtenirRecu,
    ILogger<AnnulerVenteComptoir> journal)
{
    public async Task<Resultat<RecuVenteDto>> ExecuterAsync(AnnulerVenteComptoirCommande commande, CancellationToken ct = default)
    {
        VenteComptoir? vente = await ventes.TrouverAsync(commande.VenteId, ct);
        if (vente is null || !perimetre.Autorise(vente.SiteId))
        {
            return Erreur.Introuvable("La vente");
        }

        vente.Annuler(commande.Motif);

        // Un document déjà vendu ne se supprime pas (clé étrangère) : il est toujours là.
        Document document = (await documents.TrouverAsync(vente.Vente.DocumentId, ct))!;
        document.RemettreEnStock(vente.SiteId, vente.Vente.Quantite, vente.Vente.Id, horloge.GetUtcNow());

        await uniteDeTravail.SauvegarderAsync(ct);
        journal.LogWarning("Vente au comptoir {VenteId} annulée : {Motif}", vente.Id, commande.Motif);

        return await obtenirRecu.ExecuterAsync(vente.Id, ct);
    }
}

/// <summary>Le reçu d'une vente au comptoir, de la même forme que celui d'une vente faite dans un dossier.</summary>
public sealed class ObtenirRecuVenteComptoir(
    IVenteComptoirDepot ventes,
    IApprenantDepot apprenants,
    IClientDepot clients,
    ISiteDepot sites,
    IPerimetreUtilisateur perimetre,
    ICentreDepot centres,
    ICentreCourant centreCourant)
{
    public async Task<Resultat<RecuVenteDto>> ExecuterAsync(Guid venteId, CancellationToken ct = default)
    {
        VenteComptoir? vente = await ventes.TrouverAsync(venteId, ct);
        if (vente is null || !perimetre.Autorise(vente.SiteId))
        {
            return Erreur.Introuvable("La vente");
        }

        // Une vente pointe toujours vers son acheteur et son site (clés étrangères).
        AcheteurDto acheteur = vente.ApprenantId is Guid apprenantId
            ? AcheteurDto.Depuis((await apprenants.TrouverAsync(apprenantId, ct))!)
            : AcheteurDto.Depuis((await clients.TrouverAsync(vente.ClientId!.Value, ct))!);
        Site site = (await sites.TrouverAsync(vente.SiteId, ct))!;
        Domain.Centres.Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, centreCourant, ct);

        return Resultat<RecuVenteDto>.Succes(RecuVenteDto.Depuis(
            vente.Vente, $"{acheteur.Prenom} {acheteur.Nom}", acheteur.Telephone, site, centre));
    }
}
