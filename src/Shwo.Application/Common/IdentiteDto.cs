using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Common;

public sealed record PieceIdentiteDto(TypePiece Type, string Numero, DateOnly? ExpireLe = null)
{
    public static PieceIdentiteDto Depuis(PieceIdentite piece) => new(piece.Type, piece.Numero, piece.ExpireLe);

    public PieceIdentite VersDomaine() => PieceIdentite.Creer(Type, Numero, ExpireLe);
}

/// <param name="Nationalite">Le code ISO du pays, sur deux lettres : « CM ».</param>
public sealed record EtatCivilDto(
    DateOnly? DateNaissance = null,
    string? LieuNaissance = null,
    Sexe? Sexe = null,
    string? Nationalite = null,
    string? Ville = null,
    string? Quartier = null)
{
    public static EtatCivilDto Depuis(EtatCivil e) => new(e.DateNaissance, e.LieuNaissance, e.Sexe, e.Nationalite, e.Ville, e.Quartier);

    public EtatCivil VersDomaine(DateOnly aujourdHui) =>
        EtatCivil.Creer(DateNaissance, LieuNaissance, Sexe, Nationalite, Ville, Quartier, aujourdHui);
}
