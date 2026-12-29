using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Inscriptions;

/// <summary>
/// Une transaction Mobile Money ou un virement ne s'encaisse pas deux fois. Seule exception : elle peut régler à la fois
/// le cours et les documents d'une même personne. Un parent qui paie pour deux enfants d'un seul envoi est un cas réel
/// mais rare : la référence d'une autre personne demande donc une confirmation.
/// </summary>
internal static class ReferenceDejaEnregistree
{
    public static async Task<Erreur?> RefusAsync(
        
        IReferencePaiementDepot references, ModePaiement mode, string? reference, Guid payeurId, bool estPaiement, bool partagee,
        CancellationToken ct)
    {
        // Les espèces n'ont pas de référence ; une référence oubliée est refusée par le domaine, avec son propre message.
        if (mode == ModePaiement.Especes || string.IsNullOrWhiteSpace(reference))
        {
            return null;
        }

        IReadOnlyList<OperationEnregistree> deja = await references.TrouverAsync(reference.Trim(), ct);
        if (estPaiement && deja.FirstOrDefault(o => o.ApprenantId == payeurId && o.EstPaiement) is OperationEnregistree doublon)
        {
            return Erreur.Conflit($"Cette référence est déjà enregistrée sur le reçu {ObtenirRecu.FormaterNumero(doublon.NumeroRecu)}.");
        }

        return !partagee && deja.FirstOrDefault(o => o.ApprenantId != payeurId) is OperationEnregistree autre
            ? Erreur.ReferencePartagee(
                $"Cette référence est déjà enregistrée sur le reçu {ObtenirRecu.FormaterNumero(autre.NumeroRecu)}, pour une autre personne.")
            : null;
    }
}
