using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Shwo.Domain.Inscriptions;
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

/// <summary>Des modes de paiement ⇄ texte « Especes,OrangeMoney » : lisible en base, comme les autres énumérations.</summary>
public sealed class ModesPaiementConverter() : ValueConverter<IReadOnlyList<ModePaiement>, string>(
    modes => string.Join(',', modes),
    valeur => valeur.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<ModePaiement>).ToArray());

/// <summary>Compare les listes par leur contenu : sans lui, EF ne verrait que l'adresse du tableau.</summary>
public sealed class ModesPaiementComparer() : ValueComparer<IReadOnlyList<ModePaiement>>(
    (a, b) => a == b || (a != null && b != null && a.SequenceEqual(b)),
    modes => modes.Aggregate(0, (hash, mode) => HashCode.Combine(hash, mode)),
    modes => modes.ToArray());
