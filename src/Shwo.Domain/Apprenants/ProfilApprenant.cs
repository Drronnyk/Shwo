using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Apprenants;

/// <summary>
/// Ce que le guichet demande en plus des coordonnées. Un profil est toujours valide : la pièce et la date de
/// naissance sont là, et un mineur a un parent ou tuteur.
/// </summary>
public sealed record ProfilApprenant
{
    public const int LongueurMaxProfession = 100;

    public PieceIdentite Piece { get; }

    public EtatCivil EtatCivil { get; }

    public NiveauEtudes? NiveauEtudes { get; }

    public string? Profession { get; }

    public Objectif? Objectif { get; }

    public Responsable? Responsable { get; }

    private ProfilApprenant(
        PieceIdentite piece, EtatCivil etatCivil, NiveauEtudes? niveauEtudes, string? profession, Objectif? objectif, Responsable? responsable)
    {
        Piece = piece;
        EtatCivil = etatCivil;
        NiveauEtudes = niveauEtudes;
        Profession = profession;
        Objectif = objectif;
        Responsable = responsable;
    }

    public static ProfilApprenant Creer(
        PieceIdentite? piece,
        EtatCivil? etatCivil,
        NiveauEtudes? niveauEtudes,
        string? profession,
        Objectif? objectif,
        Responsable? responsable,
        DateOnly aujourdHui)
    {
        if (piece is null)
        {
            throw new ArgumentException("La pièce d'identité est obligatoire.", nameof(piece));
        }

        if (etatCivil?.DateNaissance is null)
        {
            throw new ArgumentException("La date de naissance est obligatoire.", nameof(etatCivil));
        }

        if (niveauEtudes is NiveauEtudes n && !Enum.IsDefined(n))
        {
            throw new ArgumentException("Le niveau d'études est inconnu.", nameof(niveauEtudes));
        }

        if (objectif is Objectif o && !Enum.IsDefined(o))
        {
            throw new ArgumentException("L'objectif est inconnu.", nameof(objectif));
        }

        if (responsable is null && etatCivil.EstMineur(aujourdHui))
        {
            throw new ArgumentException("Un apprenant mineur doit avoir un parent ou tuteur.", nameof(responsable));
        }

        return new ProfilApprenant(
            piece,
            etatCivil,
            niveauEtudes,
            Garde.TexteFacultatif(profession, "La profession", LongueurMaxProfession, nameof(profession)),
            objectif,
            responsable);
    }
}
