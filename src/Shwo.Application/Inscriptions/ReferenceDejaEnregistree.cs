using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Inscriptions;

/// <summary>
/// Une transaction Mobile Money ou un virement ne s'encaisse pas deux fois. Seule exception : elle peut régler à la fois
/// le cours et les documents d'une même personne.
/// </summary>
internal static class ReferenceDejaEnregistree
{
    public static async Task<Erreur?> RefusAsync(
        IReferencePaiementDepot references, ModePaiement mode, string? reference, Guid payeurId, bool estPaiement, CancellationToken ct)
    {
        // Les espèces n'ont pas de référence ; une référence oubliée est refusée par le domaine, avec son propre message.
        if (mode == ModePaiement.Especes || string.IsNullOrWhiteSpace(reference))
        {
            return null;
        }

        OperationEnregistree? deja = (await references.TrouverAsync(reference.Trim(), ct))
            .FirstOrDefault(o => o.ApprenantId != payeurId || (estPaiement && o.EstPaiement));
        return deja is null
            ? null
            : Erreur.Conflit($"Cette référence est déjà enregistrée sur le reçu {ObtenirRecu.FormaterNumero(deja.NumeroRecu)}.");
    }
}
