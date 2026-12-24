using Shwo.Domain.Common;

namespace Shwo.Domain.ValueObjects;

/// <summary>
/// Une pièce d'identité : son type, son numéro et sa date d'expiration.
/// Une pièce expirée est acceptée : c'est au centre de décider, l'écran la signale.
/// </summary>
public sealed record PieceIdentite
{
    public const int LongueurMaxNumero = 50;

    public TypePiece Type { get; private init; }

    /// <summary>En majuscules, comme sur la pièce.</summary>
    public string Numero { get; private init; }

    public DateOnly? ExpireLe { get; private init; }

    private PieceIdentite(TypePiece type, string numero, DateOnly? expireLe)
    {
        Type = type;
        Numero = numero;
        ExpireLe = expireLe;
    }

    public static PieceIdentite Creer(TypePiece type, string? numero, DateOnly? expireLe)
    {
        if (!Enum.IsDefined(type))
        {
            throw new ArgumentException("Le type de pièce d'identité est obligatoire.", nameof(type));
        }

        if (type == TypePiece.ActeNaissance && expireLe is not null)
        {
            throw new ArgumentException("Un acte de naissance n'a pas de date d'expiration.", nameof(expireLe));
        }

        return new PieceIdentite(
            type,
            Garde.TexteObligatoire(numero, "Le numéro de la pièce d'identité", LongueurMaxNumero, nameof(numero)).ToUpperInvariant(),
            expireLe);
    }
}
