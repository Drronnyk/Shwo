using Shwo.Domain.Centres;

namespace Shwo.Domain.Tests.Centres;

public class LogoTests
{
    /// <summary>Les premiers octets d'un vrai fichier de chaque format, suivis de quelques octets quelconques.</summary>
    public static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 1, 2, 3];
    public static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3];
    public static readonly byte[] Webp = [.."RIFF"u8, 0, 0, 0, 0, .."WEBP"u8, 1, 2];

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
}
