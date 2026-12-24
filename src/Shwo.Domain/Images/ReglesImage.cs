using System.Buffers.Binary;

namespace Shwo.Domain.Images;

/// <summary>
/// Les règles communes à toutes les images importées dans Shwo (logo du centre, photos des fiches) :
/// PNG, JPEG ou WebP, 1 Mo au plus, 500 × 500 pixels au moins.
/// </summary>
/// <remarks>
/// Le format et la taille sont lus dans les premiers octets du fichier, jamais dans son nom ni dans le type annoncé
/// par le navigateur : un fichier renommé en « .png » ne passe pas. Le SVG est refusé : il peut contenir du script.
/// </remarks>
public static class ReglesImage
{
    public const int TailleMaxOctets = 1024 * 1024;

    /// <summary>La largeur et la hauteur minimales, en pixels.</summary>
    public const int CoteMinPixels = 500;

    /// <summary>Le type MIME de l'image si elle respecte toutes les règles, ou une ArgumentException.</summary>
    /// <param name="sujet">Ce que l'on importe, en tête des messages : « Le logo », « La photo »…</param>
    /// <param name="demonstratif">« celui-ci » ou « celle-ci », pour citer l'image refusée.</param>
    public static string Verifier(byte[] contenu, string sujet, string demonstratif)
    {
        ArgumentNullException.ThrowIfNull(contenu);

        if (contenu.Length == 0)
        {
            throw new ArgumentException($"{sujet} est un fichier vide.", nameof(contenu));
        }

        if (contenu.Length > TailleMaxOctets)
        {
            throw new ArgumentException($"{sujet} ne peut pas dépasser 1 Mo.", nameof(contenu));
        }

        string typeMime = Reconnaitre(contenu)
            ?? throw new ArgumentException($"{sujet} doit être une image PNG, JPEG ou WebP.", nameof(contenu));

        (int largeur, int hauteur) = Dimensions(contenu, typeMime)
            ?? throw new ArgumentException("La taille de cette image est illisible : enregistrez-la de nouveau puis réessayez.", nameof(contenu));

        if (largeur < CoteMinPixels || hauteur < CoteMinPixels)
        {
            throw new ArgumentException(
                $"{sujet} doit mesurer au moins {CoteMinPixels} × {CoteMinPixels} pixels ({demonstratif} fait {largeur} × {hauteur}).",
                nameof(contenu));
        }

        return typeMime;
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

    /// <summary>La largeur et la hauteur écrites dans l'en-tête de l'image, ou null si l'en-tête est incomplet.</summary>
    private static (int Largeur, int Hauteur)? Dimensions(ReadOnlySpan<byte> octets, string typeMime) => typeMime switch
    {
        "image/png" => DimensionsPng(octets),
        "image/jpeg" => DimensionsJpeg(octets),
        _ => DimensionsWebp(octets),
    };

    /// <summary>Le premier bloc d'un PNG est IHDR : largeur puis hauteur, sur 4 octets, poids fort en tête.</summary>
    private static (int, int)? DimensionsPng(ReadOnlySpan<byte> octets)
    {
        if (octets.Length < 24 || !octets[12..16].SequenceEqual("IHDR"u8))
        {
            return null;
        }

        return (BinaryPrimitives.ReadInt32BigEndian(octets[16..]), BinaryPrimitives.ReadInt32BigEndian(octets[20..]));
    }

    /// <summary>
    /// Un JPEG est une suite de segments « FF marqueur longueur… » : on les saute jusqu'au segment de trame (SOF),
    /// qui porte la hauteur puis la largeur. C4, C8 et CC, dans la même plage, sont d'autres segments.
    /// </summary>
    private static (int, int)? DimensionsJpeg(ReadOnlySpan<byte> octets)
    {
        int position = 2;
        while (position + 4 <= octets.Length)
        {
            if (octets[position] != 0xFF)
            {
                return null;
            }

            byte marqueur = octets[position + 1];
            if (marqueur == 0xFF)
            {
                position++; // Octet de remplissage.
                continue;
            }

            int longueur = BinaryPrimitives.ReadUInt16BigEndian(octets[(position + 2)..]);
            bool estTrame = marqueur is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC;
            if (estTrame)
            {
                return position + 9 <= octets.Length
                    ? (BinaryPrimitives.ReadUInt16BigEndian(octets[(position + 7)..]), BinaryPrimitives.ReadUInt16BigEndian(octets[(position + 5)..]))
                    : null;
            }

            if (longueur < 2)
            {
                return null;
            }

            position += 2 + longueur;
        }

        return null;
    }

    /// <summary>Le premier bloc d'un WebP dit sa variante : avec perte (VP8), sans perte (VP8L) ou étendue (VP8X).</summary>
    private static (int, int)? DimensionsWebp(ReadOnlySpan<byte> octets)
    {
        if (octets.Length < 16)
        {
            return null;
        }

        ReadOnlySpan<byte> bloc = octets[12..16];
        if (bloc.SequenceEqual("VP8 "u8))
        {
            // Après 3 octets d'en-tête de trame et le code de départ 9D 01 2A : largeur et hauteur sur 14 bits.
            if (octets.Length < 30 || !octets[23..26].SequenceEqual((ReadOnlySpan<byte>)[0x9D, 0x01, 0x2A]))
            {
                return null;
            }

            return (BinaryPrimitives.ReadUInt16LittleEndian(octets[26..]) & 0x3FFF, BinaryPrimitives.ReadUInt16LittleEndian(octets[28..]) & 0x3FFF);
        }

        if (bloc.SequenceEqual("VP8L"u8))
        {
            // Signature 0x2F, puis largeur − 1 et hauteur − 1 sur 14 bits chacune.
            if (octets.Length < 25 || octets[20] != 0x2F)
            {
                return null;
            }

            uint bits = BinaryPrimitives.ReadUInt32LittleEndian(octets[21..]);
            return ((int)(bits & 0x3FFF) + 1, (int)((bits >> 14) & 0x3FFF) + 1);
        }

        if (bloc.SequenceEqual("VP8X"u8))
        {
            // 4 octets d'options, puis largeur − 1 et hauteur − 1 sur 3 octets chacune.
            return octets.Length < 30 ? null : (Lire24Bits(octets[24..]) + 1, Lire24Bits(octets[27..]) + 1);
        }

        return null;

        static int Lire24Bits(ReadOnlySpan<byte> o) => o[0] | (o[1] << 8) | (o[2] << 16);
    }
}
