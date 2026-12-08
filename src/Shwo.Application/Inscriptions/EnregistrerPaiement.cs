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

/// <param name="NumeroRecu">Attribué par la base à l'enregistrement, par exemple « REC-000042 ».</param>
public sealed record PaiementEnregistre(Guid PaiementId, string NumeroRecu, decimal ResteAPayer, decimal Avance);

/// <summary>
/// US-08 : la secrétaire enregistre un paiement. Le paiement est daté du jour.
/// </summary>
public sealed class EnregistrerPaiement(
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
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
            ObtenirRecu.FormaterNumero(paiement.NumeroRecu),
            inscription.ResteAPayer.Valeur,
            inscription.Avance.Valeur));
    }
}
