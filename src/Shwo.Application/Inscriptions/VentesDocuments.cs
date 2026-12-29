using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Application.Documents;
using Shwo.Application.Sites;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Inscriptions;

/// <param name="PaiementId">Le paiement de cours fait juste avant : réglés ensemble, ils partagent une facture.</param>
public sealed record VendreDocumentCommande(
    Guid InscriptionId, Guid DocumentId, int Quantite, ModePaiement Mode, string? Reference, Guid? PaiementId = null,
    bool ReferencePartagee = false);

/// <param name="NumeroRecu">Attribué par la base à l'enregistrement, avec le compteur des paiements : « REC-000043 ».</param>
/// <param name="StockRestant">Les exemplaires qui restent dans le site après la vente.</param>
public sealed record VenteEnregistree(Guid VenteId, string NumeroRecu, decimal Montant, int StockRestant);

/// <summary>
/// La secrétaire vend un manuel à l'apprenant d'une inscription, payé comptant. Les exemplaires sortent
/// du stock du site de l'inscription dans le même enregistrement : la vente et le stock ne se contredisent jamais.
/// </summary>
public sealed class VendreDocument(
    IInscriptionDepot inscriptions,
    IDocumentDepot documents,
    ISiteDepot sites,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ICentreDepot centres,
    ICentreCourant centreCourant,
    IReferencePaiementDepot references,
    ILogger<VendreDocument> journal)
{
    public async Task<Resultat<VenteEnregistree>> ExecuterAsync(VendreDocumentCommande commande, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(commande.InscriptionId, ct);
        // Une inscription d'un autre site est traitée comme inexistante.
        if (inscription is null || !perimetre.Autorise(inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        if (commande.PaiementId is Guid paiementId && inscription.Paiements.All(p => p.Id != paiementId))
        {
            return Erreur.Introuvable("Le paiement");
        }

        Document? document = await documents.TrouverAsync(commande.DocumentId, ct);
        if (document is null)
        {
            return Erreur.Introuvable("Le document");
        }

        // Une inscription pointe toujours vers son site (clé étrangère).
        Site site = (await sites.TrouverAsync(inscription.SiteId, ct))!;
        if (SiteFerme.Refus(site, "ventes") is Erreur ferme)
        {
            return ferme;
        }

        if (!inscription.EstOuverte)
        {
            string etat = inscription.Statut == StatutInscription.Annulee ? "annulée" : "terminée";
            return Erreur.Conflit($"Cette inscription est {etat} : on n'y vend plus de documents.");
        }

        if (await MoyenDePaiement.RefusAsync(centres, centreCourant, commande.Mode, ct) is Erreur refus)
        {
            return refus;
        }

        if (StockVendable.Refus(document, site, commande.Quantite) is Erreur stockRefuse)
        {
            return stockRefuse;
        }

        if (await ReferenceDejaEnregistree.RefusAsync(references, commande.Mode, commande.Reference, inscription.ApprenantId, estPaiement: false, commande.ReferencePartagee, ct) is Erreur doublon)
        {
            return doublon;
        }

        VenteDocument vente = inscription.VendreDocument(
            document.Id, document.Titre, document.Prix, commande.Quantite, commande.Mode, commande.Reference, horloge.AujourdHui(), commande.PaiementId);
        document.Destocker(site.Id, vente.Quantite, vente.Id, horloge.GetUtcNow());

        await uniteDeTravail.SauvegarderAsync(ct);

        // Une trace pour la caisse, comme pour les paiements.
        journal.LogInformation(
            "Vente {NumeroRecu} : {Quantite} × « {Titre} », {Montant} FCFA en {Mode} sur l'inscription {InscriptionId}",
            ObtenirRecu.FormaterNumero(vente.NumeroRecu),
            vente.Quantite,
            vente.Titre,
            vente.Montant.Valeur,
            vente.Mode,
            inscription.Id);

        return Resultat<VenteEnregistree>.Succes(new VenteEnregistree(
            vente.Id, ObtenirRecu.FormaterNumero(vente.NumeroRecu), vente.Montant.Valeur, document.QuantiteEnStock(site.Id)));
    }
}

public sealed record AnnulerVenteDocumentCommande(Guid InscriptionId, Guid VenteId, string Motif);

/// <summary>
/// Annule une vente saisie par erreur ou un manuel rendu : la vente reste visible avec son motif,
/// et les exemplaires reviennent dans le stock du site de l'inscription.
/// </summary>
public sealed class AnnulerVenteDocument(
    IInscriptionDepot inscriptions,
    IDocumentDepot documents,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ILogger<AnnulerVenteDocument> journal)
{
    public async Task<Resultat<InscriptionDto>> ExecuterAsync(AnnulerVenteDocumentCommande commande, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(commande.InscriptionId, ct);
        if (inscription is null || !perimetre.Autorise(inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        if (inscription.Ventes.All(v => v.Id != commande.VenteId))
        {
            return Erreur.Introuvable("La vente");
        }

        VenteDocument vente = inscription.AnnulerVente(commande.VenteId, commande.Motif);

        // Un document déjà vendu ne se supprime pas (clé étrangère) : il est toujours là.
        Document document = (await documents.TrouverAsync(vente.DocumentId, ct))!;
        document.RemettreEnStock(inscription.SiteId, vente.Quantite, vente.Id, horloge.GetUtcNow());

        await uniteDeTravail.SauvegarderAsync(ct);

        journal.LogWarning(
            "Vente {VenteId} annulée sur l'inscription {InscriptionId} : {Motif}",
            vente.Id,
            inscription.Id,
            commande.Motif);

        return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(inscription, horloge.AujourdHui()));
    }
}

/// <summary>Le reçu remis après l'achat d'un document.</summary>
/// <param name="Apprenant">L'acheteur : un apprenant, ou un client pour une vente au comptoir.</param>
/// <param name="PaiementId">Le paiement dont la facture porte aussi cette vente. Null : la vente a son propre reçu.</param>
public sealed record RecuVenteDto(
    string Numero,
    DateOnly DateVente,
    string Apprenant,
    string Telephone,
    string Site,
    string Document,
    int Quantite,
    decimal PrixUnitaire,
    decimal Montant,
    ModePaiement Mode,
    string? Reference,
    bool EstAnnulee,
    string? MotifAnnulation,
    CentreDto? Centre = null,
    Guid? PaiementId = null)
{
    internal static RecuVenteDto Depuis(
        VenteDocument vente, string acheteur, string telephone, Site site, Domain.Centres.Centre? centre, Guid? paiementId = null) => new(
        ObtenirRecu.FormaterNumero(vente.NumeroRecu),
        vente.DateVente,
        acheteur,
        telephone,
        site.Nom,
        vente.Titre,
        vente.Quantite,
        vente.PrixUnitaire.Valeur,
        vente.Montant.Valeur,
        vente.Mode,
        vente.Reference,
        vente.EstAnnulee,
        vente.MotifAnnulation,
        centre is null ? null : CentreDto.Depuis(centre),
        paiementId);
}

public sealed class ObtenirRecuVente(
    IInscriptionDepot inscriptions,
    IApprenantDepot apprenants,
    ISiteDepot sites,
    IPerimetreUtilisateur perimetre,
    ICentreDepot centres,
    ICentreCourant centreCourant)
{
    public async Task<Resultat<RecuVenteDto>> ExecuterAsync(Guid inscriptionId, Guid venteId, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(inscriptionId, ct);
        // Comme pour les paiements : un apprenant connecté ne lit que ses propres reçus.
        if (inscription is null || !perimetre.AutoriseApprenant(inscription.ApprenantId, inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        VenteDocument? vente = inscription.Ventes.SingleOrDefault(v => v.Id == venteId);
        if (vente is null)
        {
            return Erreur.Introuvable("La vente");
        }

        Apprenant apprenant = (await apprenants.TrouverAsync(inscription.ApprenantId, ct))!;
        Site site = (await sites.TrouverAsync(inscription.SiteId, ct))!;
        Domain.Centres.Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, centreCourant, ct);

        return Resultat<RecuVenteDto>.Succes(RecuVenteDto.Depuis(
            vente,
            $"{apprenant.Prenom} {apprenant.Nom}",
            apprenant.Telephone.Valeur,
            site,
            centre,
            inscription.Paiements.SingleOrDefault(p => inscription.VentesRegleesAvec(p).Contains(vente))?.Id));
    }
}
