using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Inscriptions;

public sealed record AnnulerPaiementCommande(Guid InscriptionId, Guid PaiementId, string Motif);

/// <summary>
/// US-10 : annuler un paiement saisi par erreur ou refusé par l'opérateur. Le paiement n'est pas
/// supprimé : il reste visible avec son motif, pour garder la trace de ce qui s'est passé.
/// </summary>
public sealed class AnnulerPaiement(
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ILogger<AnnulerPaiement> journal)
{
    public async Task<Resultat<InscriptionDto>> ExecuterAsync(AnnulerPaiementCommande commande, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(commande.InscriptionId, ct);
        // Une inscription d'un autre site est traitée comme inexistante.
        if (inscription is null || !perimetre.Autorise(inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        if (inscription.Paiements.All(p => p.Id != commande.PaiementId))
        {
            return Erreur.Introuvable("Le paiement");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        inscription.GenererEcheancesJusquAu(aujourdHui);
        inscription.AnnulerPaiement(commande.PaiementId, commande.Motif);

        await uniteDeTravail.SauvegarderAsync(ct);

        // Avertissement et non information : une annulation est rare et mérite d'être relue.
        journal.LogWarning(
            "Paiement {PaiementId} annulé sur l'inscription {InscriptionId} : {Motif}",
            commande.PaiementId,
            inscription.Id,
            commande.Motif);

        return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(inscription, aujourdHui));
    }
}
