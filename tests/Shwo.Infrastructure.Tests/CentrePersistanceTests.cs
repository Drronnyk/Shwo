using Shwo.Domain.Centres;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

public class CentrePersistanceTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    private static readonly DateTimeOffset Ouverture = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Un_centre_est_relu_avec_ses_coordonnees_et_son_etat()
    {
        Centre centre = Centre.Creer("BingDeutsch", Ouverture);
        centre.ModifierInformations(
            "BingDeutsch", "Rue Joss, Akwa", Telephone.Creer("677123456"), "contact@bingdeutsch.cm", "Les frais ne sont pas remboursés.");
        centre.Suspendre();

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Centres.Add(centre);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Centre? relu = await lecture.Centres.FindAsync(centre.Id);

        Assert.NotNull(relu);
        Assert.Equal("BingDeutsch", relu.Nom);
        Assert.Equal("Rue Joss, Akwa", relu.Adresse);
        Assert.Equal(Telephone.Creer("677123456"), relu.Telephone);
        Assert.Equal("contact@bingdeutsch.cm", relu.Email);
        Assert.Equal("Les frais ne sont pas remboursés.", relu.MentionsRecu);
        Assert.Equal(Ouverture, relu.CreeLe);
        Assert.False(relu.Actif);
    }

    [Fact]
    public async Task Un_centre_sans_coordonnees_est_relu_avec_des_champs_vides()
    {
        Centre centre = Centre.Creer("Centre neuf", Ouverture);

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Centres.Add(centre);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Centre? relu = await lecture.Centres.FindAsync(centre.Id);

        Assert.NotNull(relu);
        Assert.Null(relu.Adresse);
        Assert.Null(relu.Telephone);
        Assert.Null(relu.Email);
        Assert.True(relu.Actif);
    }
}
