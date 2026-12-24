using Shwo.Domain.Images;

namespace Shwo.Domain.Centres;

/// <summary>
/// Le logo d'un centre, imprimé sur ses reçus. Une image PNG, JPEG ou WebP d'au plus 1 Mo,
/// d'au moins 500 × 500 pixels : tous les logos restent nets une fois imprimés, et uniformes d'un centre à l'autre.
/// </summary>
/// <remarks>
/// Les règles sont celles de toutes les images de Shwo (<see cref="ReglesImage"/>).
/// Les logos déjà enregistrés sont relus tels quels : la règle s'applique à l'import, pas à la lecture.
/// </remarks>
public sealed class Logo
{
    public const int TailleMaxOctets = ReglesImage.TailleMaxOctets;

    /// <summary>La largeur et la hauteur minimales, en pixels.</summary>
    public const int CoteMinPixels = ReglesImage.CoteMinPixels;

    public byte[] Contenu { get; }

    public string TypeMime { get; }

    private Logo(byte[] contenu, string typeMime)
    {
        Contenu = contenu;
        TypeMime = typeMime;
    }

    public static Logo Creer(byte[] contenu) => new(contenu, ReglesImage.Verifier(contenu, "Le logo", "celui-ci"));
}
