namespace Shwo.Domain.ValueObjects;

/// <summary>La pièce présentée au guichet.</summary>
public enum TypePiece
{
    Cni = 1,
    Passeport = 2,

    /// <summary>Le récépissé remis en attendant la CNI.</summary>
    Recepisse = 3,

    /// <summary>Pour un mineur qui n'a pas encore de CNI. Il n'expire pas.</summary>
    ActeNaissance = 4,
}
