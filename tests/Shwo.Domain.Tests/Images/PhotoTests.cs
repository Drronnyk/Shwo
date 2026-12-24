using Shwo.Domain.Apprenants;
using Shwo.Domain.Images;
using Shwo.Domain.Personnel;
using Shwo.Domain.Tests.Centres;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Images;

public class PhotoTests
{
    private static readonly DateTimeOffset Le = new(2026, 12, 24, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Une_photo_suit_les_memes_regles_que_le_logo()
    {
        Guid fiche = Guid.NewGuid();

        Photo photo = Photo.Creer(fiche, LogoTests.Jpeg);

        Assert.Equal((fiche, "image/jpeg"), (photo.SujetId, photo.TypeMime));
        Assert.Contains("La photo doit mesurer au moins 500 × 500 pixels",
            Assert.Throws<ArgumentException>(() => Photo.Creer(fiche, LogoTests.EnTetePng(499, 500))).Message);
        Assert.Contains("PNG, JPEG ou WebP", Assert.Throws<ArgumentException>(() => Photo.Creer(fiche, [.. "%PDF-1.7"u8])).Message);
        Assert.Contains("vide", Assert.Throws<ArgumentException>(() => Photo.Creer(fiche, [])).Message);
        byte[] lourde = new byte[ReglesImage.TailleMaxOctets + 1];
        Assert.Contains("1 Mo", Assert.Throws<ArgumentException>(() => Photo.Creer(fiche, lourde)).Message);
        Assert.Throws<ArgumentException>(() => Photo.Creer(Guid.Empty, LogoTests.Png));
    }

    [Fact]
    public void Remplacer_par_une_image_refusee_garde_l_ancienne()
    {
        Photo photo = Photo.Creer(Guid.NewGuid(), LogoTests.Png);

        Assert.Throws<ArgumentException>(() => photo.Remplacer(LogoTests.EnTeteJpeg(100, 100)));
        Assert.Equal((LogoTests.Png, "image/png"), (photo.Contenu, photo.TypeMime));

        photo.Remplacer(LogoTests.Webp);
        Assert.Equal((LogoTests.Webp, "image/webp"), (photo.Contenu, photo.TypeMime));
    }

    [Fact]
    public void La_photo_d_un_apprenant_archive_ne_change_plus()
    {
        Apprenant apprenant = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Guid.NewGuid());
        apprenant.NoterPhoto(Le);
        Assert.Equal(Le, apprenant.PhotoModifieeLe);
        apprenant.Archiver(Le);

        InvalidOperationException erreur = Assert.Throws<InvalidOperationException>(() => apprenant.NoterPhoto(null));

        Assert.Equal("Impossible de changer la photo d'un apprenant archivé.", erreur.Message);
        Assert.Equal(Le, apprenant.PhotoModifieeLe);
    }

    [Fact]
    public void La_photo_d_un_membre_desactive_ne_change_plus()
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            "Ngo", "Esther", Telephone.Creer("677000111"), null, RolePersonnel.Secretaire, Guid.NewGuid(), [], Le);
        membre.NoterPhoto(Le);
        membre.Desactiver();

        InvalidOperationException erreur = Assert.Throws<InvalidOperationException>(() => membre.NoterPhoto(null));

        Assert.Equal("Impossible de changer la photo d'un membre du personnel désactivé.", erreur.Message);
    }
}
