using Microsoft.EntityFrameworkCore;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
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
    public async Task Les_moyens_de_paiement_choisis_sont_relus_et_un_changement_est_enregistre()
    {
        Centre centre = Centre.Creer("Centre des moyens", Ouverture);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Centres.Add(centre);
            await db.SaveChangesAsync();
        }

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            Centre relu = (await db.Centres.FindAsync(centre.Id))!;
            Assert.Equal(4, relu.ModesPaiement.Count);
            relu.ChoisirStyleRecu(StyleRecu.Compact);
            relu.ModifierMessageRelance("Bonjour {prénom}");
            relu.ChoisirModesPaiement([ModePaiement.VirementBancaire, ModePaiement.Especes]);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Centre apres = (await lecture.Centres.FindAsync(centre.Id))!;
        Assert.Equal([ModePaiement.Especes, ModePaiement.VirementBancaire], apres.ModesPaiement);
        Assert.Equal(StyleRecu.Compact, apres.StyleRecu);
        Assert.Equal("Bonjour {prénom}", apres.MessageRelance);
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

public class LogoEtNumerotationTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    // L'en-tête d'un vrai PNG de 500 × 500 pixels (bloc IHDR), la taille minimale d'un logo.
    private static readonly byte[] Png =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, 0x01, 0xF4, 0, 0, 0x01, 0xF4, 8, 6, 0, 0, 0];
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    private async Task<Guid> NouveauCentreAsync()
    {
        Shwo.Domain.Centres.Centre centre = Shwo.Domain.Centres.Centre.Creer($"Centre {Guid.NewGuid():N}", DateTimeOffset.UtcNow);
        await using ShwoDbContext db = postgres.NouveauContexteSansCentre();
        db.Centres.Add(centre);
        await db.SaveChangesAsync();
        return centre.Id;
    }

    private static int _compteurLangues;

    /// <summary>Un code de langue différent à chaque appel : chaque inscription a sa propre langue.</summary>
    private static string CodeUnique()
    {
        int n = Interlocked.Increment(ref _compteurLangues);
        return new([(char)('a' + (n / 26 % 26)), (char)('a' + (n % 26))]);
    }

    /// <summary>Une inscription neuve dans ce centre, ses paiements pas encore enregistrés.</summary>
    private async Task<Shwo.Domain.Inscriptions.Inscription> PreparerAsync(Guid centreId, params decimal[] montants)
    {
        Shwo.Domain.Referentiel.Site site = Shwo.Domain.Referentiel.Site.Creer($"Site {Guid.NewGuid():N}", "Douala");
        Shwo.Domain.Referentiel.Langue langue = Shwo.Domain.Referentiel.Langue.Creer("Allemand", CodeUnique());
        Shwo.Domain.Referentiel.Tarif tarif = Shwo.Domain.Referentiel.Tarif.Creer(
            langue.Id, site.Id, Shwo.Domain.Referentiel.Niveau.A1, Montant.Creer(60_000m));
        Shwo.Domain.Apprenants.Apprenant apprenant = Shwo.Domain.Apprenants.Apprenant.Creer(
            "Ngo", "Marie", Telephone.Creer("677123456"), null, Shwo.Domain.Apprenants.LangueInterface.Francais, site.Id);

        await using (ShwoDbContext db = postgres.NouveauContexte(centreId))
        {
            db.AddRange(site, langue, tarif, apprenant);
            await db.SaveChangesAsync();
        }

        Shwo.Domain.Inscriptions.Inscription inscription = Shwo.Domain.Inscriptions.Inscription.Creer(
            apprenant.Id, site.Id, tarif, Montant.Creer(10_000m), Le20Mars, 12);
        foreach (decimal montant in montants)
        {
            inscription.EnregistrerPaiement(Montant.Creer(montant), Shwo.Domain.Inscriptions.ModePaiement.Especes, null, Le20Mars);
        }

        return inscription;
    }

    /// <summary>Enregistre l'inscription et renvoie les numéros de reçu attribués, dans l'ordre des paiements.</summary>
    private async Task<IReadOnlyList<long>> EnregistrerAsync(Guid centreId, Shwo.Domain.Inscriptions.Inscription inscription)
    {
        await using ShwoDbContext db = postgres.NouveauContexte(centreId);
        db.Inscriptions.Add(inscription);
        await db.SaveChangesAsync();
        return inscription.Paiements.Select(p => p.NumeroRecu).ToList();
    }

    private async Task<IReadOnlyList<long>> PayerAsync(Guid centreId, params decimal[] montants) =>
        await EnregistrerAsync(centreId, await PreparerAsync(centreId, montants));

    [Fact]
    public async Task Le_logo_est_relu_avec_son_type_puis_retire()
    {
        Guid centreId = await NouveauCentreAsync();
        await using (ShwoDbContext db = postgres.NouveauContexteSansCentre())
        {
            Shwo.Domain.Centres.Centre centre = await db.Centres.SingleAsync(c => c.Id == centreId);
            centre.DefinirLogo(Shwo.Domain.Centres.Logo.Creer(Png), DateTimeOffset.UtcNow);
            await db.SaveChangesAsync();
        }

        await using (ShwoDbContext lecture = postgres.NouveauContexteSansCentre())
        {
            Shwo.Domain.Centres.Centre relu = await lecture.Centres.SingleAsync(c => c.Id == centreId);
            Assert.Equal("image/png", relu.Logo!.TypeMime);
            Assert.Equal(Png, relu.Logo.Contenu);
            Assert.NotNull(relu.LogoModifieLe);

            relu.RetirerLogo();
            await lecture.SaveChangesAsync();
        }

        await using ShwoDbContext apres = postgres.NouveauContexteSansCentre();
        Assert.Null((await apres.Centres.SingleAsync(c => c.Id == centreId)).Logo);
    }

    [Fact]
    public async Task Chaque_centre_numerote_ses_recus_a_partir_de_1_sans_trou()
    {
        Guid centreA = await NouveauCentreAsync();
        Guid centreB = await NouveauCentreAsync();

        IReadOnlyList<long> premiersA = await PayerAsync(centreA, 10_000m, 5_000m);
        IReadOnlyList<long> premiersB = await PayerAsync(centreB, 20_000m);
        IReadOnlyList<long> suiteA = await PayerAsync(centreA, 7_000m);

        Assert.Equal([1L, 2L], premiersA);
        Assert.Equal([1L], premiersB);
        Assert.Equal([3L], suiteA);
    }

    [Fact]
    public async Task Deux_guichets_qui_encaissent_en_meme_temps_n_obtiennent_jamais_le_meme_numero()
    {
        Guid centre = await NouveauCentreAsync();

        List<Shwo.Domain.Inscriptions.Inscription> inscriptions = [];
        for (int i = 0; i < 5; i++)
        {
            inscriptions.Add(await PreparerAsync(centre, 1_000m));
        }

        IReadOnlyList<long>[] numeros = await Task.WhenAll(inscriptions.Select(i => EnregistrerAsync(centre, i)));

        Assert.Equal([1L, 2L, 3L, 4L, 5L], numeros.SelectMany(n => n).Order());
    }
}
