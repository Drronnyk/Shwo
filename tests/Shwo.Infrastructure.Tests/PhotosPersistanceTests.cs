using Microsoft.EntityFrameworkCore;
using Shwo.Domain.Centres;
using Shwo.Domain.Images;

namespace Shwo.Infrastructure.Tests;

/// <summary>La table des photos : relue telle quelle, une seule par fiche, invisible d'un autre centre.</summary>
public sealed class PhotosPersistanceTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    private static readonly byte[] Png =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, 0x01, 0xF4, 0, 0, 0x01, 0xF4, 8, 6, 0, 0, 0];

    private async Task<Guid> AjouterAsync()
    {
        Guid fiche = Guid.NewGuid();
        await using var db = postgres.NouveauContexte();
        db.Photos.Add(Photo.Creer(fiche, Png));
        await db.SaveChangesAsync();
        return fiche;
    }

    [Fact]
    public async Task Une_photo_est_relue_a_l_identique()
    {
        Guid fiche = await AjouterAsync();

        await using var lecture = postgres.NouveauContexte();
        Photo relue = await lecture.Photos.SingleAsync(p => p.SujetId == fiche);

        Assert.Equal(Png, relue.Contenu);
        Assert.Equal("image/png", relue.TypeMime);
    }

    [Fact]
    public async Task Une_fiche_n_a_qu_une_photo()
    {
        Guid fiche = await AjouterAsync();

        await using var db = postgres.NouveauContexte();
        db.Photos.Add(Photo.Creer(fiche, Png));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Un_autre_centre_ne_voit_pas_la_photo()
    {
        Guid fiche = await AjouterAsync();
        Centre autre = Centre.Creer("Autre centre", DateTimeOffset.UtcNow);
        await using (var db = postgres.NouveauContexteSansCentre())
        {
            db.Centres.Add(autre);
            await db.SaveChangesAsync();
        }

        await using var lecture = postgres.NouveauContexte(autre.Id);

        Assert.False(await lecture.Photos.AnyAsync(p => p.SujetId == fiche));
    }
}
