using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Inscriptions;

public sealed record EnregistrerPaiementCommande(
    Guid InscriptionId,
    decimal Montant,
    ModePaiement Mode,
    string? Reference);

public sealed record PaiementEnregistre(Guid PaiementId, decimal ResteAPayer, decimal Avance);

/// <summary>
/// US-08 : la secrétaire enregistre un paiement. Le paiement est daté du jour.
/// </summary>
public sealed class EnregistrerPaiement(
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge)
{
    public async Task<Resultat<PaiementEnregistre>> ExecuterAsync(
        EnregistrerPaiementCommande commande,
        CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(commande.InscriptionId, ct);
        if (inscription is null)
        {
            return Erreur.Introuvable("L'inscription");
        }

        DateOnly aujourdHui = horloge.AujourdHui();

        // On met d'abord les échéances à jour, pour que le reste à payer affiché soit exact.
        inscription.GenererEcheancesJusquAu(aujourdHui);

        Paiement paiement = inscription.EnregistrerPaiement(
            Montant.Creer(commande.Montant),
            commande.Mode,
            commande.Reference,
            aujourdHui);

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<PaiementEnregistre>.Succes(new PaiementEnregistre(
            paiement.Id,
            inscription.ResteAPayer.Valeur,
            inscription.Avance.Valeur));
    }
}
