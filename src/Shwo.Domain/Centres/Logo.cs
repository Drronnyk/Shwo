namespace Shwo.Domain.Centres;

/// <summary>
/// Le logo d'un centre, imprimé sur ses reçus. Une image PNG, JPEG ou WebP d'au plus 1 Mo.
/// </summary>
/// <remarks>
/// Le format est reconnu aux premiers octets du fichier, jamais à son nom ni au type annoncé par le navigateur :
/// un fichier renommé en « .png » ne passe pas. Le SVG est refusé : il peut contenir du script.
/// </remarks>
public sealed class Logo
{
    public const int TailleMaxOctets = 1024 * 1024;

    public byte[] Contenu { get; }

    public string TypeMime { get; }

    private Logo(byte[] contenu, string typeMime)
    {
        Contenu = contenu;
        TypeMime = typeMime;
    }

    public static Logo Creer(byte[] contenu)
    {
        ArgumentNullException.ThrowIfNull(contenu);

        if (contenu.Length == 0)
        {
            throw new ArgumentException("Le fichier du logo est vide.", nameof(contenu));
        }

        if (contenu.Length > TailleMaxOctets)
        {
            throw new ArgumentException("Le logo ne peut pas dépasser 1 Mo.", nameof(contenu));
        }

        string typeMime = Reconnaitre(contenu)
            ?? throw new ArgumentException("Le logo doit être une image PNG, JPEG ou WebP.", nameof(contenu));

        return new Logo(contenu, typeMime);
    }

    private static string? Reconnaitre(ReadOnlySpan<byte> octets)
    {
        if (octets.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
        {
            return "image/png";
        }

        if (octets.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
        {
            return "image/jpeg";
        }

        // WebP : « RIFF », 4 octets de taille, puis « WEBP ».
        if (octets.Length >= 12 && octets[..4].SequenceEqual("RIFF"u8) && octets[8..12].SequenceEqual("WEBP"u8))
        {
            return "image/webp";
        }

        return null;
    }
}
