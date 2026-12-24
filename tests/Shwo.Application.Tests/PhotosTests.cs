using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Images;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Examens;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>La photo d'une fiche : importée, remplacée, retirée, et vue seulement par qui voit la fiche.</summary>
public class PhotosTests
{
    /// <summary>Les en-têtes de PNG de 500 et de 640 pixels de côté.</summary>
    private static readonly byte[] Png500 = Png(0x01, 0xF4);
    private static readonly byte[] Png640 = Png(0x02, 0x80);

    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxExamenDepot _examens = new();
    private readonly FauxPhotoDepot _photos = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2026, 12, 24, 9, 0, 0, TimeSpan.Zero));
    private readonly Apprenant _aicha = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, Akwa);

    public PhotosTests() => _apprenants.Ajouter(_aicha);

    private static byte[] Png(byte fort, byte faible) =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, fort, faible, 0, 0, fort, faible, 8, 6, 0, 0, 0];

    private FichesAvecPhoto Fiches(FauxPerimetre? perimetre) =>
        new(_apprenants, new FauxMembrePersonnelDepot(), _examens, new FauxDocumentDepot(), perimetre ?? FauxPerimetre.Tous);

    private DefinirPhoto Definir(FauxPerimetre? perimetre = null) => new(Fiches(perimetre), _photos, _uniteDeTravail, _horloge);

    private RetirerPhoto Retirer(FauxPerimetre? perimetre = null) => new(Fiches(perimetre), _photos, _uniteDeTravail);

    private ObtenirPhoto Obtenir(FauxPerimetre? perimetre = null) => new(Fiches(perimetre), _photos);

    [Fact]
    public async Task Importer_puis_remplacer_garde_une_seule_photo_et_change_sa_date()
    {
        await Definir().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id, Png500);
        DateTimeOffset? premiere = _aicha.PhotoModifieeLe;
        _horloge.Advance(TimeSpan.FromMinutes(5));

        Resultat<PhotoModifieeDto> resultat = await Definir().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id, Png640);

        Assert.Equal(_horloge.GetUtcNow(), resultat.Valeur!.PhotoModifieeLe);
        Assert.NotEqual(premiere, _aicha.PhotoModifieeLe);
        Assert.Equal(Png640, Assert.Single(_photos.Photos).Contenu);
        Assert.Equal(2, _uniteDeTravail.NombreDeSauvegardes);
        Assert.Equal(Png640, (await Obtenir().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id)).Valeur!.Contenu);
    }

    [Fact]
    public async Task Une_image_refusee_ne_change_rien()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Definir().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id, Png(0, 100)));

        Assert.Null(_aicha.PhotoModifieeLe);
        Assert.Empty(_photos.Photos);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Retirer_efface_l_image_et_ne_fait_rien_la_seconde_fois()
    {
        await Definir().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id, Png500);

        Assert.True((await Retirer().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id)).EstSucces);
        Assert.True((await Retirer().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id)).EstSucces);

        Assert.Empty(_photos.Photos);
        Assert.Null(_aicha.PhotoModifieeLe);
        Assert.Equal(2, _uniteDeTravail.NombreDeSauvegardes);
        Assert.Equal("introuvable", (await Obtenir().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id)).Erreur!.Code);
    }

    [Fact]
    public async Task Le_visage_d_un_apprenant_est_introuvable_depuis_un_autre_site_ou_par_un_autre_apprenant()
    {
        await Definir().ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id, Png500);
        FauxPerimetre autreSite = new(Bastos);
        FauxPerimetre camarade = new(Akwa, Guid.NewGuid());

        Assert.Equal("introuvable", (await Obtenir(autreSite).ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id)).Erreur!.Code);
        Assert.Equal("introuvable", (await Obtenir(camarade).ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id)).Erreur!.Code);
        Assert.Equal("introuvable", (await Definir(autreSite).ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id, Png640)).Erreur!.Code);
        Assert.Equal("introuvable", (await Retirer(autreSite).ExecuterAsync(SujetPhoto.Apprenant, _aicha.Id)).Erreur!.Code);
        Assert.Equal(Png500, Assert.Single(_photos.Photos).Contenu);
    }

    [Fact]
    public async Task L_identifiant_est_cherche_parmi_les_fiches_demandees_seulement()
    {
        Examen goethe = Examen.Creer("Goethe-Zertifikat B1", null, Guid.NewGuid(), Niveau.B1);
        _examens.Ajouter(goethe);

        Assert.True((await Definir().ExecuterAsync(SujetPhoto.Examen, goethe.Id, Png500)).EstSucces);

        // Passer par une autre sorte de fiche ne contourne pas les droits de la première.
        Assert.Equal("introuvable", (await Obtenir().ExecuterAsync(SujetPhoto.Examen, _aicha.Id)).Erreur!.Code);
    }
}
