using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Inscriptions;

public sealed record AnnulerInscriptionCommande(Guid InscriptionId, string Motif);

/// <summary>
/// Annule une inscription faite par erreur : plus rien n'est dû et sa place se libère. Elle reste visible avec son motif.
/// </summary>
public sealed class AnnulerInscription(
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ILogger<AnnulerInscription> journal)
{
    public async Task<Resultat<InscriptionDto>> ExecuterAsync(AnnulerInscriptionCommande commande, CancellationToken ct = default)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(commande.InscriptionId, ct);
        // Une inscription d'un autre site est traitée comme inexistante.
        if (inscription is null || !perimetre.Autorise(inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        inscription.Annuler(commande.Motif, aujourdHui);
        if (inscription.PrecedenteId is Guid precedenteId && await inscriptions.TrouverAsync(precedenteId, ct) is Inscription precedente)
        {
            precedente.ReprendreAvance(inscription);
        }

        await uniteDeTravail.SauvegarderAsync(ct);

        journal.LogWarning("Inscription {InscriptionId} annulée : {Motif}", inscription.Id, inscription.MotifAnnulation);

        return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(inscription, aujourdHui));
    }
}
