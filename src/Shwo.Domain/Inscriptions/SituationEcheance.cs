using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Ce qui a été payé et ce qui reste dû sur une échéance, à un instant donné.
/// </summary>
public sealed record SituationEcheance(Echeance Echeance, Montant MontantPaye, Montant ResteAPayer)
{
    public bool EstSoldee => ResteAPayer == Montant.Zero;
}
