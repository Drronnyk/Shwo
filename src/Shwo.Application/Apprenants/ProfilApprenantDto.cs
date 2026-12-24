using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Apprenants;

public sealed record ResponsableDto(string Nom, Filiation Filiation, string Telephone)
{
    public static ResponsableDto Depuis(Responsable r) => new(r.Nom, r.Filiation, r.Telephone.Valeur);

    public Responsable VersDomaine() => Responsable.Creer(Nom, Filiation, Domain.ValueObjects.Telephone.Creer(Telephone));
}

/// <summary>Le profil d'un apprenant, sous la même forme à la saisie et à la lecture.</summary>
/// <param name="Piece">
/// Obligatoire à la saisie. À la lecture : null si la fiche est ancienne, ou si le lecteur n'a pas à voir la pièce.
/// </param>
/// <param name="EtatCivil">Obligatoire à la saisie. À la lecture : null si la fiche est ancienne.</param>
/// <param name="Responsable">Le parent ou tuteur, obligatoire pour un mineur.</param>
public sealed record ProfilApprenantDto(
    PieceIdentiteDto? Piece,
    EtatCivilDto? EtatCivil,
    NiveauEtudes? NiveauEtudes = null,
    string? Profession = null,
    Objectif? Objectif = null,
    ResponsableDto? Responsable = null)
{
    public ProfilApprenant VersDomaine(DateOnly aujourdHui) => ProfilApprenant.Creer(
        Piece?.VersDomaine(),
        EtatCivil?.VersDomaine(aujourdHui),
        NiveauEtudes,
        Profession,
        Objectif,
        Responsable?.VersDomaine(),
        aujourdHui);

    public static ProfilApprenantDto Depuis(Apprenant a, bool avecPiece) => new(
        avecPiece && a.Piece is not null ? PieceIdentiteDto.Depuis(a.Piece) : null,
        a.EtatCivil is null ? null : EtatCivilDto.Depuis(a.EtatCivil),
        a.NiveauEtudes,
        a.Profession,
        a.Objectif,
        a.Responsable is null ? null : ResponsableDto.Depuis(a.Responsable));
}
