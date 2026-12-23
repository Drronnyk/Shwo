using Microsoft.EntityFrameworkCore;
using Shwo.Domain.Documents;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Persistance;
using Shwo.Infrastructure.Persistance.Depots;

namespace Shwo.Infrastructure.Tests;

/// <summary>Le catalogue, le stock par site et son historique, relus de la vraie base.</summary>
public sealed class DocumentsPersistanceTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    private static readonly DateTimeOffset Lundi = new(2027, 3, 22, 9, 0, 0, TimeSpan.Zero);
    private static int _langues;

    private async Task<(Site Akwa, Site Bastos, Langue Allemand)> PreparerAsync()
    {
        Site akwa = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        Site bastos = Site.Creer($"Bastos {Guid.NewGuid():N}", "Yaoundé");
        int n = Interlocked.Increment(ref _langues);
        Langue allemand = Langue.Creer($"Allemand {n}", new string([(char)('a' + (n / 26 % 26)), (char)('a' + (n % 26))]));
        await using ShwoDbContext db = postgres.NouveauContexte();
        db.Sites.AddRange(akwa, bastos);
        db.Langues.Add(allemand);
        await db.SaveChangesAsync();
        return (akwa, bastos, allemand);
    }

    [Fact]
    public async Task Un_document_est_relu_avec_son_stock_par_site_et_son_historique()
    {
        (Site akwa, Site bastos, Langue allemand) = await PreparerAsync();
        Document document = Document.Creer($"Menschen {Guid.NewGuid():N}", allemand.Id, Niveau.A1, Montant.Creer(15_000m));
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Documents.Add(document);
            document.MettreEnStock(akwa.Id, 20, Lundi);
            await db.SaveChangesAsync();
        }

        // Comme dans un cas d'usage : le document est relu (sans son historique), puis reçoit une nouvelle entrée.
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            Document relu = (await new DocumentDepot(db).TrouverAsync(document.Id, CancellationToken.None))!;
            Assert.Empty(relu.Mouvements);
            relu.MettreEnStock(akwa.Id, 5, Lundi.AddDays(1));
            relu.MettreEnStock(bastos.Id, 3, Lundi.AddDays(2));
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        DocumentDepot depot = new(lecture);
        Document final = (await depot.TrouverAsync(document.Id, CancellationToken.None))!;
        Assert.Equal((allemand.Id, Niveau.A1, Montant.Creer(15_000m), true), (final.LangueId, final.Niveau, final.Prix, final.Actif));
        Assert.Equal((25, 3), (final.QuantiteEnStock(akwa.Id), final.QuantiteEnStock(bastos.Id)));

        IReadOnlyList<MouvementStock> historiqueAkwa = await depot.ListerMouvementsAsync(document.Id, akwa.Id, 100, CancellationToken.None);
        Assert.Equal([(5, 25), (20, 20)], historiqueAkwa.Select(m => (m.Quantite, m.StockApres)));
        Assert.Equal(3, (await depot.ListerMouvementsAsync(document.Id, null, 100, CancellationToken.None)).Count);
    }

    [Fact]
    public async Task Le_titre_est_compare_sans_tenir_compte_des_majuscules()
    {
        string titre = $"Netzwerk {Guid.NewGuid():N}";
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Documents.Add(Document.Creer(titre, null, null, Montant.Creer(9_000m)));
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        DocumentDepot depot = new(lecture);
        Assert.True(await depot.TitreExisteAsync($"  {titre.ToUpperInvariant()} ", null, CancellationToken.None));
        Assert.False(await depot.TitreExisteAsync($"Autre {titre}", null, CancellationToken.None));
    }

    [Fact]
    public async Task Deux_guichets_qui_touchent_le_meme_stock_en_meme_temps_ne_s_ecrasent_pas()
    {
        (Site akwa, _, _) = await PreparerAsync();
        Document document = Document.Creer($"Cahier {Guid.NewGuid():N}", null, null, Montant.Creer(2_000m));
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Documents.Add(document);
            document.MettreEnStock(akwa.Id, 10, Lundi);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext premier = postgres.NouveauContexte();
        await using ShwoDbContext second = postgres.NouveauContexte();
        Document vuParLePremier = await premier.Documents.SingleAsync(d => d.Id == document.Id);
        Document vuParLeSecond = await second.Documents.SingleAsync(d => d.Id == document.Id);

        vuParLePremier.MettreEnStock(akwa.Id, 4, Lundi);
        await premier.SaveChangesAsync();
        vuParLeSecond.MettreEnStock(akwa.Id, 6, Lundi);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Assert.Equal(14, (await lecture.Documents.SingleAsync(d => d.Id == document.Id)).QuantiteEnStock(akwa.Id));
    }

    [Fact]
    public async Task Un_centre_ne_voit_pas_les_documents_d_un_autre()
    {
        Document document = Document.Creer($"Dictionnaire {Guid.NewGuid():N}", null, null, Montant.Creer(8_000m));
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Documents.Add(document);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext autreCentre = postgres.NouveauContexte(Guid.NewGuid());
        Assert.False(await autreCentre.Documents.AnyAsync(d => d.Id == document.Id));
    }
}
