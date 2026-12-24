using Shwo.Domain.Common;

namespace Shwo.Domain.Images;

/// <summary>
/// L'image d'une fiche : le visage d'un apprenant ou d'un membre du personnel, le logo d'un examen,
/// la couverture d'un document. Une seule par fiche : en importer une autre remplace la première.
/// </summary>
/// <remarks>
/// Une entité à part, et non une propriété de la fiche : lire une liste de 50 apprenants ne doit pas charger
/// 50 Mo d'images. La fiche ne retient que la date de sa photo (<see cref="IAvecPhoto"/>).
/// </remarks>
public sealed class Photo : Entite
{
    /// <summary>L'identifiant de la fiche illustrée. Les identifiants sont uniques, toutes tables confondues.</summary>
    public Guid SujetId { get; private set; }

    public byte[] Contenu { get; private set; }

    public string TypeMime { get; private set; }

    private Photo(Guid sujetId, byte[] contenu, string typeMime)
    {
        SujetId = sujetId;
        Contenu = contenu;
        TypeMime = typeMime;
    }

    public static Photo Creer(Guid sujetId, byte[] contenu) =>
        new(Garde.IdObligatoire(sujetId, "La fiche", nameof(sujetId)), contenu, Verifier(contenu));

    /// <summary>Une image refusée laisse l'ancienne en place.</summary>
    public void Remplacer(byte[] contenu)
    {
        TypeMime = Verifier(contenu);
        Contenu = contenu;
    }

    private static string Verifier(byte[] contenu) => ReglesImage.Verifier(contenu, "La photo", "celle-ci");
}
