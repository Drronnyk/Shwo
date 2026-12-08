using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Shwo.Domain.ValueObjects;

namespace Shwo.Infrastructure.Persistance.Conversions;

/// <summary>
/// Montant ⇄ numeric(12,0). La lecture repasse par Montant.Creer : une valeur invalide
/// en base (modifiée à la main, par exemple) est détectée dès le chargement.
/// </summary>
public sealed class MontantConverter() : ValueConverter<Montant, decimal>(
    montant => montant.Valeur,
    valeur => Montant.Creer(valeur));

/// <summary>Telephone ⇄ texte au format « +237XXXXXXXXX ».</summary>
public sealed class TelephoneConverter() : ValueConverter<Telephone, string>(
    telephone => telephone.Valeur,
    valeur => Telephone.Creer(valeur));
