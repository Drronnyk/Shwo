using System.Buffers.Binary;
using Shwo.Domain.Centres;

namespace Shwo.Domain.Tests.Centres;

public class LogoTests
{
    /// <summary>Des en-têtes de vrais fichiers de chaque format, en 500 × 500 pixels, la taille minimale.</summary>
    public static readonly byte[] Png = EnTetePng(500, 500);
    public static readonly byte[] Jpeg = EnTeteJpeg(500, 500);
    public static readonly byte[] Webp = EnTeteWebpVp8(500, 500);

    /// <summary>Signature, puis le bloc IHDR : largeur et hauteur sur 4 octets, poids fort en tête.</summary>
    public static byte[] EnTetePng(int largeur, int hauteur)
    {
        byte[] octets = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, .."IHDR"u8, 0, 0, 0, 0, 0, 0, 0, 0, 8, 6, 0, 0, 0];
        BinaryPrimitives.WriteInt32BigEndian(octets.AsSpan(16), largeur);
        BinaryPrimitives.WriteInt32BigEndian(octets.AsSpan(20), hauteur);
        return octets;
    }

    /// <summary>Début d'image, un segment APP0 (JFIF), puis le segment de trame (SOF0 ou SOF2) qui porte la taille.</summary>
    public static byte[] EnTeteJpeg(int largeur, int hauteur, byte marqueurTrame = 0xC0)
    {
        byte[] octets =
        [
            0xFF, 0xD8,
            0xFF, 0xE0, 0x00, 0x10, .."JFIF"u8, 0, 1, 1, 0, 0, 1, 0, 1, 0, 0,
            0xFF, marqueurTrame, 0x00, 0x11, 8, 0, 0, 0, 0, 3, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1,
        ];
        BinaryPrimitives.WriteUInt16BigEndian(octets.AsSpan(25), (ushort)hauteur);
        BinaryPrimitives.WriteUInt16BigEndian(octets.AsSpan(27), (ushort)largeur);
        return octets;
    }

    /// <summary>WebP avec perte (« VP8 ») : la taille suit le code de départ 9D 01 2A, sur 14 bits, poids faible en tête.</summary>
    public static byte[] EnTeteWebpVp8(int largeur, int hauteur)
    {
        byte[] octets = [.."RIFF"u8, 0, 0, 0, 0, .."WEBP"u8, .."VP8 "u8, 0, 0, 0, 0, 0, 0, 0, 0x9D, 0x01, 0x2A, 0, 0, 0, 0];
        BinaryPrimitives.WriteUInt16LittleEndian(octets.AsSpan(26), (ushort)largeur);
        BinaryPrimitives.WriteUInt16LittleEndian(octets.AsSpan(28), (ushort)hauteur);
        return octets;
    }

    /// <summary>WebP sans perte (« VP8L ») : signature 0x2F, puis largeur − 1 et hauteur − 1 sur 14 bits chacune.</summary>
    public static byte[] EnTeteWebpVp8L(int largeur, int hauteur)
    {
        byte[] octets = [.."RIFF"u8, 0, 0, 0, 0, .."WEBP"u8, .."VP8L"u8, 0, 0, 0, 0, 0x2F, 0, 0, 0, 0];
        uint bits = (uint)(largeur - 1) | ((uint)(hauteur - 1) << 14);
        BinaryPrimitives.WriteUInt32LittleEndian(octets.AsSpan(21), bits);
        return octets;
    }

    /// <summary>WebP étendu (« VP8X ») : 4 octets d'options, puis largeur − 1 et hauteur − 1 sur 3 octets chacune.</summary>
    public static byte[] EnTeteWebpVp8X(int largeur, int hauteur)
    {
        byte[] octets = [.."RIFF"u8, 0, 0, 0, 0, .."WEBP"u8, .."VP8X"u8, 10, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        Ecrire24Bits(octets.AsSpan(24), largeur - 1);
        Ecrire24Bits(octets.AsSpan(27), hauteur - 1);
        return octets;

        static void Ecrire24Bits(Span<byte> cible, int valeur)
        {
            cible[0] = (byte)valeur;
            cible[1] = (byte)(valeur >> 8);
            cible[2] = (byte)(valeur >> 16);
        }
    }

    [Fact]
    public void Un_png_est_reconnu_a_ses_premiers_octets()
    {
        Logo logo = Logo.Creer(Png);

        Assert.Equal("image/png", logo.TypeMime);
        Assert.Equal(Png, logo.Contenu);
    }

    [Fact]
    public void Un_jpeg_et_un_webp_sont_reconnus()
    {
        Assert.Equal("image/jpeg", Logo.Creer(Jpeg).TypeMime);
        Assert.Equal("image/webp", Logo.Creer(Webp).TypeMime);
    }

    [Fact]
    public void Un_fichier_qui_n_est_pas_une_image_est_refuse_meme_renomme()
    {
        byte[] pdf = [.."%PDF-1.7"u8];

        ArgumentException erreur = Assert.Throws<ArgumentException>(() => Logo.Creer(pdf));

        Assert.Contains("PNG, JPEG ou WebP", erreur.Message);
    }

    [Fact]
    public void Un_svg_est_refuse()
    {
        byte[] svg = [.."<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>"u8];

        Assert.Throws<ArgumentException>(() => Logo.Creer(svg));
    }

    [Fact]
    public void Un_fichier_vide_est_refuse()
    {
        Assert.Throws<ArgumentException>(() => Logo.Creer([]));
    }

    [Fact]
    public void Un_logo_trop_lourd_est_refuse()
    {
        byte[] lourd = new byte[Logo.TailleMaxOctets + 1];
        Png.CopyTo(lourd, 0);

        ArgumentException erreur = Assert.Throws<ArgumentException>(() => Logo.Creer(lourd));

        Assert.Contains("1 Mo", erreur.Message);
    }

    [Fact]
    public void Un_logo_de_1_mo_tout_juste_est_accepte()
    {
        byte[] contenu = new byte[Logo.TailleMaxOctets];
        Png.CopyTo(contenu, 0);

        Assert.Equal("image/png", Logo.Creer(contenu).TypeMime);
    }

    public static TheoryData<string, byte[]> TropPetits => new()
    {
        { "PNG trop étroit", EnTetePng(499, 800) },
        { "PNG trop bas", EnTetePng(800, 499) },
        { "JPEG", EnTeteJpeg(320, 200) },
        { "JPEG progressif", EnTeteJpeg(320, 200, marqueurTrame: 0xC2) },
        { "WebP avec perte", EnTeteWebpVp8(320, 200) },
        { "WebP sans perte", EnTeteWebpVp8L(320, 200) },
        { "WebP étendu", EnTeteWebpVp8X(320, 200) },
    };

    [Theory]
    [MemberData(nameof(TropPetits))]
    public void Un_logo_de_moins_de_500_pixels_de_cote_est_refuse(string format, byte[] contenu)
    {
        ArgumentException erreur = Assert.Throws<ArgumentException>(() => Logo.Creer(contenu));

        Assert.Contains("au moins 500 × 500 pixels", erreur.Message);
        Assert.False(string.IsNullOrEmpty(format));
    }

    [Fact]
    public void Le_message_donne_la_taille_de_l_image_refusee()
    {
        ArgumentException erreur = Assert.Throws<ArgumentException>(() => Logo.Creer(EnTeteJpeg(320, 200)));

        Assert.Contains("320 × 200", erreur.Message);
    }

    public static TheoryData<string, byte[]> AssezGrands => new()
    {
        { "PNG carré", EnTetePng(500, 500) },
        { "PNG rectangulaire", EnTetePng(1200, 600) },
        { "JPEG", EnTeteJpeg(800, 800) },
        { "JPEG progressif", EnTeteJpeg(800, 800, marqueurTrame: 0xC2) },
        { "WebP avec perte", EnTeteWebpVp8(640, 640) },
        { "WebP sans perte", EnTeteWebpVp8L(640, 640) },
        { "WebP étendu", EnTeteWebpVp8X(4000, 4000) },
    };

    [Theory]
    [MemberData(nameof(AssezGrands))]
    public void Un_logo_d_au_moins_500_pixels_de_cote_est_accepte(string format, byte[] contenu)
    {
        Logo logo = Logo.Creer(contenu);

        Assert.False(string.IsNullOrEmpty(format));
        Assert.Equal(contenu, logo.Contenu);
    }

    [Fact]
    public void Une_image_dont_la_taille_est_illisible_est_refusee()
    {
        // La signature d'un PNG, mais coupé avant sa largeur et sa hauteur.
        byte[] tronque = EnTetePng(800, 800)[..14];

        ArgumentException erreur = Assert.Throws<ArgumentException>(() => Logo.Creer(tronque));

        Assert.Contains("taille", erreur.Message);
    }
}
