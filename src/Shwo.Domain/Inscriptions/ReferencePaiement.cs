using Shwo.Domain.Common;

namespace Shwo.Domain.Inscriptions;

/// <summary>La règle commune aux paiements et aux ventes : le Mobile Money et le virement exigent leur référence, les espèces n'en ont pas.</summary>
internal static class ReferencePaiement
{
    public static string? Verifier(ModePaiement mode, string? reference)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentException("Le mode de paiement est inconnu.", nameof(mode));
        }

        return mode switch
        {
            ModePaiement.Especes => null,
            ModePaiement.VirementBancaire => Garde.TexteObligatoire(
                reference, "La référence du virement", Paiement.LongueurMaxReference, nameof(reference)),
            _ => Garde.TexteObligatoire(
                reference, "La référence de la transaction Mobile Money", Paiement.LongueurMaxReference, nameof(reference)),
        };
    }
}
