using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Application.Documents;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Domain.Ventes;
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

    private async Task<Inscription> InscriptionAsync(Site site, Langue langue)
    {
        Tarif tarif = Tarif.Creer(langue.Id, site.Id, Niveau.A1, Montant.Creer(60_000m));
        Apprenant apprenant = Apprenant.Creer(
            "Ndongo", "Paul", Telephone.Creer("677 00 11 22"), $"paul-{Guid.NewGuid():N}@exemple.cm", LangueInterface.Francais, site.Id);
        Inscription inscription = Inscription.Creer(apprenant.Id, site.Id, tarif, Montant.Creer(10_000m), DateOnly.FromDateTime(Lundi.Date), 12);
        await using ShwoDbContext db = postgres.NouveauContexte();
        db.AddRange(tarif, apprenant, inscription);
        await db.SaveChangesAsync();
        return inscription;
    }

    [Fact]
    public async Task Une_vente_est_relue_avec_l_inscription_et_partage_le_compteur_des_recus()
    {
        (Site akwa, _, Langue allemand) = await PreparerAsync();
        Inscription inscription = await InscriptionAsync(akwa, allemand);
        Document document = Document.Creer($"Menschen {Guid.NewGuid():N}", allemand.Id, Niveau.A1, Montant.Creer(15_000m));
        document.MettreEnStock(akwa.Id, 10, Lundi);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Documents.Add(document);
            await db.SaveChangesAsync();
        }

        Paiement paiement;
        VenteDocument vente;
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            Inscription relue = (await new InscriptionDepot(db).TrouverAsync(inscription.Id, CancellationToken.None))!;
            Document stocke = (await new DocumentDepot(db).TrouverAsync(document.Id, CancellationToken.None))!;
            paiement = relue.EnregistrerPaiement(Montant.Creer(10_000m), ModePaiement.OrangeMoney, "OM-42", DateOnly.FromDateTime(Lundi.Date));
            vente = relue.VendreDocument(document.Id, stocke.Titre, stocke.Prix, 2, ModePaiement.OrangeMoney, "OM-42", DateOnly.FromDateTime(Lundi.Date), paiement.Id);
            stocke.Destocker(akwa.Id, 2, vente.Id, Lundi);
            await db.SaveChangesAsync();
        }

        // Un seul compteur par centre : le reçu de la vente suit celui du paiement, sans doublon.
        Assert.True(paiement.NumeroRecu > 0);
        Assert.Equal(paiement.NumeroRecu + 1, vente.NumeroRecu);

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Inscription finale = (await new InscriptionDepot(lecture).TrouverAsync(inscription.Id, CancellationToken.None))!;
        VenteDocument relue2 = Assert.Single(finale.Ventes);
        Assert.Equal(
            (document.Id, document.Titre, 2, Montant.Creer(30_000m), ModePaiement.OrangeMoney, "OM-42", vente.NumeroRecu, false),
            (relue2.DocumentId, relue2.Titre, relue2.Quantite, relue2.Montant, relue2.Mode, relue2.Reference, relue2.NumeroRecu, relue2.EstAnnulee));

        Assert.Equal(paiement.Id, relue2.PaiementId);

        DocumentDepot depot = new(lecture);
        Assert.Equal(8, (await depot.TrouverAsync(document.Id, CancellationToken.None))!.QuantiteEnStock(akwa.Id));
        MouvementStock sortie = (await depot.ListerMouvementsAsync(document.Id, akwa.Id, 100, CancellationToken.None))[0];
        Assert.Equal((TypeMouvementStock.Vente, 2, 8, (Guid?)vente.Id), (sortie.Type, sortie.Quantite, sortie.StockApres, sortie.VenteId));
    }

    [Fact]
    public async Task Une_remise_est_relue_comptee_a_part_des_ventes_et_ne_se_fait_pas_deux_fois_a_deux_guichets()
    {
        (Site akwa, _, Langue allemand) = await PreparerAsync();
        Inscription remise = await InscriptionAsync(akwa, allemand);
        (_, _, Langue autreLangue) = await PreparerAsync();
        Inscription enAttente = await InscriptionAsync(akwa, autreLangue);
        Document document = Document.Creer($"Menschen {Guid.NewGuid():N}", allemand.Id, Niveau.A1, Montant.Creer(15_000m));
        document.MettreEnStock(akwa.Id, 10, Lundi);
        DateOnly jour = DateOnly.FromDateTime(Lundi.Date);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Documents.Add(document);
            (await db.Langues.SingleAsync(l => l.Id == allemand.Id)).DefinirNiveaux([(Niveau.A1, 12, null, [document.Id])]);
            InscriptionDepot depot = new(db);
            (await depot.TrouverAsync(remise.Id, CancellationToken.None))!.ComprendreLivre(document.Id, document.Titre);
            (await depot.TrouverAsync(enAttente.Id, CancellationToken.None))!.ComprendreLivre(document.Id, document.Titre);
            await db.SaveChangesAsync();
        }

        async Task RemettreAsync(ShwoDbContext db, Inscription inscription, Document stocke)
        {
            LivreCompris livre = inscription.RemettreLivre(inscription.LivresCompris[0].Id, jour);
            stocke.SortirLivreCompris(akwa.Id, livre.Id, Lundi);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext premier = postgres.NouveauContexte();
        await using ShwoDbContext second = postgres.NouveauContexte();
        Inscription vueParLePremier = (await new InscriptionDepot(premier).TrouverAsync(remise.Id, CancellationToken.None))!;
        Inscription vueParLeSecond = (await new InscriptionDepot(second).TrouverAsync(remise.Id, CancellationToken.None))!;
        Document stockDuPremier = await premier.Documents.SingleAsync(d => d.Id == document.Id);
        Document stockDuSecond = await second.Documents.SingleAsync(d => d.Id == document.Id);
        await RemettreAsync(premier, vueParLePremier, stockDuPremier);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => RemettreAsync(second, vueParLeSecond, stockDuSecond));

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Assert.Equal([document.Id], (await lecture.Langues.SingleAsync(l => l.Id == allemand.Id)).LivresCompris(Niveau.A1));
        LivreCompris relu = Assert.Single((await new InscriptionDepot(lecture).TrouverAsync(remise.Id, CancellationToken.None))!.LivresCompris);
        Assert.Equal((document.Titre, (DateOnly?)jour), (relu.Titre, relu.RemisLe));

        DocumentDepot documents = new(lecture);
        Assert.Equal([new SortiesSiteDto(akwa.Id, 0, 1, 1)], await documents.CompterSortiesAsync(document.Id, null, CancellationToken.None));
        Assert.Empty(await documents.CompterSortiesAsync(document.Id, Guid.NewGuid(), CancellationToken.None));
        MouvementStock sortie = (await documents.ListerMouvementsAsync(document.Id, akwa.Id, 100, CancellationToken.None))
            .Single(m => m.Type == TypeMouvementStock.Remise);
        Assert.Equal((1, 9, (Guid?)relu.Id, (Guid?)null), (sortie.Quantite, sortie.StockApres, sortie.LivreComprisId, sortie.VenteId));
    }

    [Fact]
    public async Task Une_reference_se_retrouve_dans_les_paiements_et_les_ventes_encore_valables()
    {
        (Site akwa, _, Langue allemand) = await PreparerAsync();
        Inscription inscription = await InscriptionAsync(akwa, allemand);
        Document document = Document.Creer($"Menschen {Guid.NewGuid():N}", null, null, Montant.Creer(15_000m));
        Apprenant client = Apprenant.CreerClient("Éto", "Rose", Telephone.Creer("699887766"), akwa.Id);
        string reference = $"Om-{Guid.NewGuid():N}";
        DateOnly jour = DateOnly.FromDateTime(Lundi.Date);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.AddRange(document, client);
            Inscription relue = (await new InscriptionDepot(db).TrouverAsync(inscription.Id, CancellationToken.None))!;
            relue.AnnulerPaiement(relue.EnregistrerPaiement(Montant.Creer(1_000m), ModePaiement.OrangeMoney, reference, jour).Id, "Erreur");
            relue.EnregistrerPaiement(Montant.Creer(1_000m), ModePaiement.OrangeMoney, reference, jour);
            relue.VendreDocument(document.Id, document.Titre, document.Prix, 1, ModePaiement.OrangeMoney, reference, jour);
            db.VentesComptoir.Add(VenteComptoir.Creer(
                client, akwa.Id, document.Id, document.Titre, document.Prix, 1, ModePaiement.OrangeMoney, reference, jour));
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        IReadOnlyList<OperationEnregistree> trouvees =
            await new ReferencePaiementDepot(lecture).TrouverAsync(reference.ToLowerInvariant(), CancellationToken.None);

        Assert.Equal(
            [(inscription.ApprenantId, true), (inscription.ApprenantId, false), (client.Id, false)],
            trouvees.Select(o => (o.ApprenantId, o.EstPaiement)));
        Assert.All(trouvees, o => Assert.True(o.NumeroRecu > 0));
        await using ShwoDbContext autreCentre = postgres.NouveauContexte(Guid.NewGuid());
        Assert.Empty(await new ReferencePaiementDepot(autreCentre).TrouverAsync(reference, CancellationToken.None));
    }

    [Fact]
    public async Task Une_vente_annulee_est_relue_avec_son_motif()
    {
        (Site akwa, _, Langue allemand) = await PreparerAsync();
        Inscription inscription = await InscriptionAsync(akwa, allemand);
        Document document = Document.Creer($"Cahier {Guid.NewGuid():N}", null, null, Montant.Creer(2_000m));
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Documents.Add(document);
            await db.SaveChangesAsync();
        }

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            Inscription relue = (await new InscriptionDepot(db).TrouverAsync(inscription.Id, CancellationToken.None))!;
            VenteDocument vente = relue.VendreDocument(document.Id, document.Titre, document.Prix, 1, ModePaiement.Especes, null, DateOnly.FromDateTime(Lundi.Date));
            await db.SaveChangesAsync();
            relue.AnnulerVente(vente.Id, "  Erreur de saisie ");
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        VenteDocument finale = Assert.Single((await new InscriptionDepot(lecture).TrouverAsync(inscription.Id, CancellationToken.None))!.Ventes);
        Assert.Equal((true, "Erreur de saisie"), (finale.EstAnnulee, finale.MotifAnnulation));
    }
}
