using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Inscriptions;

/// <param name="ReferencePartagee">Confirmé au guichet : une seule transaction a payé pour deux personnes.</param>
public sealed record EnregistrerPaiementCommande(
    Guid InscriptionId,
    decimal Montant,
    ModePaiement Mode,
    string? Reference,
    bool ReferencePartagee = false);

/// <param name="NumeroRecu">Attribué par la base à l'enregistrement, par exemple « REC-000042 ».</param>
public sealed record PaiementEnregistre(Guid PaiementId, string NumeroRecu, decimal ResteAPayer, decimal Avance);

/// <summary>
/// US-08 : la secrétaire enregistre un paiement. Le paiement est daté du jour.
/// </summary>
public sealed class EnregistrerPaiement(
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ICentreDepot centres,
    ICentreCourant centreCourant,
    IReferencePaiementDepot references,
    ILogger<EnregistrerPaiement> journal)
{
    public async Task<Resultat<PaiementEnregistre>> ExecuterAsync(
        EnregistrerPaiementCommande commande,
        CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(commande.InscriptionId, ct);
        // Une inscription d'un autre site est traitée comme inexistante.
        if (inscription is null || !perimetre.Autorise(inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        if (inscription.Statut == StatutInscription.Annulee)
        {
            return Erreur.Conflit("Cette inscription est annulée : on n'y encaisse plus.");
        }

        if (await MoyenDePaiement.RefusAsync(centres, centreCourant, commande.Mode, ct) is Erreur refus)
        {
            return refus;
        }

        if (await ReferenceDejaEnregistree.RefusAsync(references, commande.Mode, commande.Reference, inscription.ApprenantId, estPaiement: true, commande.ReferencePartagee, ct) is Erreur doublon)
        {
            return doublon;
        }

        DateOnly aujourdHui = horloge.AujourdHui();

        Paiement paiement = inscription.EnregistrerPaiement(
            Montant.Creer(commande.Montant),
            commande.Mode,
            commande.Reference,
            aujourdHui);

        await uniteDeTravail.SauvegarderAsync(ct);

        // Une trace pour la caisse : en cas de litige, on retrouve qui a encaissé quoi, et quand.
        journal.LogInformation(
            "Paiement {NumeroRecu} : {Montant} FCFA en {Mode} sur l'inscription {InscriptionId}",
            ObtenirRecu.FormaterNumero(paiement.NumeroRecu),
            paiement.Montant.Valeur,
            paiement.Mode,
            inscription.Id);

        return Resultat<PaiementEnregistre>.Succes(new PaiementEnregistre(
            paiement.Id,
            ObtenirRecu.FormaterNumero(paiement.NumeroRecu),
            inscription.ResteAPayer.Valeur,
            inscription.Avance.Valeur));
    }
}
