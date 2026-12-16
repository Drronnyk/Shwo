using Microsoft.EntityFrameworkCore;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// Deux centres dans la même base : chacun ne voit que ses propres données, sans que le code
/// des cas d'usage ait à y penser. L'étiquette du centre est posée et filtrée par EF Core.
/// </summary>
public class IsolationCentresTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    private static readonly DateOnly Debut = new(2027, 3, 20);

    private async Task<Guid> NouveauCentreAsync(string nom)
    {
        Centre centre = Centre.Creer($"{nom} {Guid.NewGuid():N}", DateTimeOffset.UtcNow);
        await using ShwoDbContext db = postgres.NouveauContexte();
        db.Centres.Add(centre);
        await db.SaveChangesAsync();
        return centre.Id;
    }

    /// <summary>Un site, une langue, un tarif, un apprenant inscrit et une secrétaire, dans ce centre.</summary>
    private async Task<(Site Site, Langue Langue, Apprenant Apprenant, Inscription Inscription)> RemplirAsync(Guid centreId, string code)
    {
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        Langue langue = Langue.Creer("Allemand", code);
        langue.DefinirNiveaux([(Niveau.A1, 12)]);
        langue.ActiverSur(site.Id);
        Tarif tarif = Tarif.Creer(langue.Id, site.Id, Niveau.A1, Montant.Creer(60_000m));
        Apprenant apprenant = Apprenant.Creer("Ngo", "Marie", Telephone.Creer("677123456"), null, LangueInterface.Francais, site.Id);
        MembrePersonnel secretaire = MembrePersonnel.Creer(
            "Ndongo", "Awa", Telephone.Creer("699123456"), null, RolePersonnel.Secretaire, site.Id, [], DateTimeOffset.UtcNow);

        await using (ShwoDbContext db = postgres.NouveauContexte(centreId))
        {
            db.AddRange(site, langue, tarif, apprenant, secretaire);
            await db.SaveChangesAsync();
        }

        Inscription inscription = Inscription.Creer(apprenant.Id, site.Id, tarif, Montant.Creer(10_000m), Debut, 12);
        inscription.EnregistrerPaiement(Montant.Creer(10_000m), ModePaiement.Especes, null, Debut);
        await using (ShwoDbContext db = postgres.NouveauContexte(centreId))
        {
            db.Inscriptions.Add(inscription);
            await db.SaveChangesAsync();
        }

        return (site, langue, apprenant, inscription);
    }

    [Fact]
    public async Task Un_centre_ne_voit_aucune_donnee_d_un_autre_centre()
    {
        Guid centreA = await NouveauCentreAsync("A");
        Guid centreB = await NouveauCentreAsync("B");
        var a = await RemplirAsync(centreA, "de");
        var b = await RemplirAsync(centreB, "de");

        await using ShwoDbContext lecture = postgres.NouveauContexte(centreA);

        Assert.Equal([a.Site.Id], await lecture.Sites.Select(s => s.Id).ToListAsync());
        Assert.Equal([a.Langue.Id], await lecture.Langues.Select(l => l.Id).ToListAsync());
        Assert.Equal([a.Apprenant.Id], await lecture.Apprenants.Select(x => x.Id).ToListAsync());
        Assert.Equal([a.Inscription.Id], await lecture.Inscriptions.Select(i => i.Id).ToListAsync());
        Assert.Single(await lecture.Tarifs.ToListAsync());
        Assert.Single(await lecture.MembresPersonnel.ToListAsync());
        Assert.Single(await lecture.Set<Echeance>().ToListAsync(), e => e.Type == TypeEcheance.FraisInscription);
        Assert.Single(await lecture.Set<Paiement>().ToListAsync());

        // Même en le visant par son identifiant, l'apprenant de l'autre centre est introuvable.
        Assert.Null(await lecture.Apprenants.SingleOrDefaultAsync(x => x.Id == b.Apprenant.Id));
        Assert.Null(await lecture.Inscriptions.SingleOrDefaultAsync(i => i.Id == b.Inscription.Id));
    }

    [Fact]
    public async Task Une_donnee_enregistree_recoit_l_etiquette_du_centre_courant()
    {
        Guid centre = await NouveauCentreAsync("Etiquette");
        var donnees = await RemplirAsync(centre, "en");

        await using ShwoDbContext lecture = postgres.NouveauContexte(centre);
        Site site = await lecture.Sites.SingleAsync(s => s.Id == donnees.Site.Id);

        Assert.Equal(centre, lecture.Entry(site).Property<Guid>(ShwoDbContext.ColonneCentre).CurrentValue);
    }

    [Fact]
    public async Task Deux_centres_peuvent_enseigner_la_meme_langue_avec_le_meme_code()
    {
        Guid centreA = await NouveauCentreAsync("Code A");
        Guid centreB = await NouveauCentreAsync("Code B");

        await RemplirAsync(centreA, "es");
        await RemplirAsync(centreB, "es");
    }

    [Fact]
    public async Task Un_centre_ne_peut_pas_avoir_deux_langues_avec_le_meme_code()
    {
        Guid centre = await NouveauCentreAsync("Doublon");
        await RemplirAsync(centre, "it");

        await using ShwoDbContext db = postgres.NouveauContexte(centre);
        db.Langues.Add(Langue.Creer("Italien", "it"));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Enregistrer_sans_centre_courant_est_refuse()
    {
        await using ShwoDbContext db = postgres.NouveauContexteSansCentre();
        db.Sites.Add(Site.Creer($"Orphelin {Guid.NewGuid():N}", "Douala"));

        InvalidOperationException erreur = await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());

        Assert.Contains("centre", erreur.Message);
    }
}
