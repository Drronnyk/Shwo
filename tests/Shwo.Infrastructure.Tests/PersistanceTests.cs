using Microsoft.EntityFrameworkCore;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Persistance;
using Shwo.Infrastructure.Persistance.Depots;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// Chaque test écrit avec un contexte, puis relit avec un autre : on est sûr de lire la base
/// et non les objets gardés en mémoire par EF Core.
/// </summary>
public class PersistanceTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    private async Task<(Site Site, Langue Langue, Tarif Tarif, Apprenant Apprenant)> ReferentielAsync()
    {
        Site site = Site.Creer($"Douala {Guid.NewGuid():N}", "Douala");
        Langue langue = Langue.Creer("Anglais", CodeDeLangueUnique());
        Tarif tarif = Tarif.Creer(langue.Id, site.Id, Niveau.B1, Montant.Creer(75_000m));
        Apprenant apprenant = Apprenant.Creer(
            "Mbarga", "Aïcha", Telephone.Creer("677 12 34 56"), $"aicha-{Guid.NewGuid():N}@exemple.cm", LangueInterface.Anglais, site.Id);

        await using ShwoDbContext db = postgres.NouveauContexte();
        db.AddRange(site, langue, tarif, apprenant);
        await db.SaveChangesAsync();

        return (site, langue, tarif, apprenant);
    }

    private static int _compteurLangues;

    /// <summary>Un code de langue différent à chaque appel (« aa », « ab »…), car le code est unique en base.</summary>
    private static string CodeDeLangueUnique()
    {
        int n = Interlocked.Increment(ref _compteurLangues);
        return new([(char)('a' + (n / 26 % 26)), (char)('a' + (n % 26))]);
    }

    [Fact]
    public async Task Un_apprenant_est_relu_avec_son_telephone_et_sa_langue_d_interface()
    {
        (_, _, _, Apprenant apprenant) = await ReferentielAsync();

        await using ShwoDbContext db = postgres.NouveauContexte();
        Apprenant relu = await db.Apprenants.SingleAsync(a => a.Id == apprenant.Id);

        Assert.Equal(Telephone.Creer("+237677123456"), relu.Telephone);
        Assert.Equal(apprenant.Email, relu.Email);
        Assert.StartsWith("aicha-", relu.Email);
        Assert.Equal(LangueInterface.Anglais, relu.LangueInterface);
    }

    [Fact]
    public async Task Une_fiche_ancienne_se_relit_sans_profil_puis_se_complete()
    {
        (_, _, _, Apprenant ancien) = await ReferentielAsync();
        DateOnly aujourdHui = new(2027, 5, 20);
        ProfilApprenant profil = ProfilApprenant.Creer(
            PieceIdentite.Creer(TypePiece.ActeNaissance, "2010/123", null),
            EtatCivil.Creer(new DateOnly(2010, 6, 1), "Bafoussam", Sexe.Feminin, "CM", "Douala", "Makepe", aujourdHui),
            NiveauEtudes.Bepc,
            "Élève",
            Objectif.RegroupementFamilial,
            Responsable.Creer("Rose Mbarga", Filiation.OncleOuTante, Telephone.Creer("+33612345678")),
            aujourdHui);

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            Apprenant relu = await db.Apprenants.SingleAsync(a => a.Id == ancien.Id);
            Assert.Null(relu.Piece);
            Assert.Null(relu.EtatCivil);
            Assert.Null(relu.Responsable);

            relu.Renseigner(profil);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Apprenant complet = await lecture.Apprenants.SingleAsync(a => a.Id == ancien.Id);
        Assert.Equal(profil.Piece, complet.Piece);
        Assert.Equal(profil.EtatCivil, complet.EtatCivil);
        Assert.Equal(NiveauEtudes.Bepc, complet.NiveauEtudes);
        Assert.Equal("Élève", complet.Profession);
        Assert.Equal(Objectif.RegroupementFamilial, complet.Objectif);
        Assert.Equal(profil.Responsable, complet.Responsable);
    }

    [Fact]
    public async Task Une_inscription_est_relue_complete_avec_ses_echeances_et_ses_paiements()
    {
        (Site site, _, Tarif tarif, Apprenant apprenant) = await ReferentielAsync();
        Inscription inscription = Inscription.Creer(apprenant.Id, site.Id, tarif, Montant.Creer(10_000m), Le20Mars, 12);
        inscription.EnregistrerPaiement(Montant.Creer(20_000m), ModePaiement.OrangeMoney, "OM-123", Le20Mars);
        Paiement annule = inscription.EnregistrerPaiement(Montant.Creer(5_000m), ModePaiement.Especes, null, Le20Mars);
        inscription.AnnulerPaiement(annule.Id, "Billet refusé");

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Inscriptions.Add(inscription);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Inscription? relue = await new InscriptionDepot(lecture).TrouverAsync(inscription.Id, CancellationToken.None);

        Assert.NotNull(relue);
        Assert.Equal(2, relue.Echeances.Count);
        Assert.Equal(2, relue.Paiements.Count);
        Assert.Equal(Montant.Creer(75_000m), relue.Prix);
        Assert.Equal(Montant.Creer(85_000m), relue.TotalDu);
        Assert.Equal(Montant.Creer(65_000m), relue.ResteAPayer);
        Assert.Equal("Billet refusé", relue.Paiements.Single(p => p.EstAnnule).MotifAnnulation);
        Assert.Equal(new DateOnly(2027, 6, 12), relue.DateFinNiveau);
    }

    [Fact]
    public async Task Les_modifications_d_une_inscription_relue_sont_sauvegardees()
    {
        (Site site, _, Tarif tarif, Apprenant apprenant) = await ReferentielAsync();
        Inscription inscription = Inscription.Creer(apprenant.Id, site.Id, tarif, Montant.Creer(10_000m), Le20Mars, 12);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Inscriptions.Add(inscription);
            await db.SaveChangesAsync();
        }

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            Inscription relue = (await new InscriptionDepot(db).TrouverAsync(inscription.Id, CancellationToken.None))!;
            relue.EnregistrerPaiement(Montant.Creer(35_000m), ModePaiement.MtnMobileMoney, "MTN-9", Le20Mars);
            await db.SauvegarderAsync(CancellationToken.None);
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Inscription finale = (await new InscriptionDepot(lecture).TrouverAsync(inscription.Id, CancellationToken.None))!;
        Assert.Equal(2, finale.Echeances.Count);
        Assert.Equal(Montant.Creer(50_000m), finale.ResteAPayer);
    }

    [Fact]
    public async Task Les_frais_d_inscription_d_une_langue_sont_relus()
    {
        Langue langue = Langue.Creer("Allemand", CodeDeLangueUnique(), fraisInscription: Montant.Creer(15_000m));
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Langues.Add(langue);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Langue relue = (await new LangueDepot(lecture).TrouverAsync(langue.Id, CancellationToken.None))!;
        Assert.Equal(Montant.Creer(15_000m), relue.FraisInscription);
    }

    [Fact]
    public async Task Chaque_paiement_recoit_un_numero_de_recu_unique_et_croissant()
    {
        (Site site, _, Tarif tarif, Apprenant apprenant) = await ReferentielAsync();
        Inscription inscription = Inscription.Creer(apprenant.Id, site.Id, tarif, Montant.Creer(10_000m), Le20Mars, 12);
        Paiement premier = inscription.EnregistrerPaiement(Montant.Creer(10_000m), ModePaiement.Especes, null, Le20Mars);
        Assert.Equal(0, premier.NumeroRecu); // pas encore enregistré : pas de numéro

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Inscriptions.Add(inscription);
            await db.SaveChangesAsync();
        }

        Paiement second;
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            Inscription relue = (await new InscriptionDepot(db).TrouverAsync(inscription.Id, CancellationToken.None))!;
            second = relue.EnregistrerPaiement(Montant.Creer(5_000m), ModePaiement.OrangeMoney, "OM-1", Le20Mars);
            await db.SauvegarderAsync(CancellationToken.None);
        }

        // EF Core relit le numéro attribué par PostgreSQL juste après l'insertion.
        Assert.True(premier.NumeroRecu > 0);
        Assert.True(second.NumeroRecu > premier.NumeroRecu);
    }

    [Fact]
    public async Task Les_inscriptions_d_un_site_sont_listees_completes_quel_que_soit_leur_statut()
    {
        (Site site, _, Tarif tarif, Apprenant apprenant) = await ReferentielAsync();
        (Site autreSite, _, _, Apprenant autreApprenant) = await ReferentielAsync();
        Inscription active = Inscription.Creer(apprenant.Id, site.Id, tarif, Montant.Creer(10_000m), Le20Mars, 12);
        active.EnregistrerPaiement(Montant.Creer(5_000m), ModePaiement.Especes, null, Le20Mars);
        Inscription terminee = Inscription.Creer(apprenant.Id, site.Id, tarif, Montant.Creer(10_000m), Le20Mars, 12);
        terminee.Terminer(Le20Mars);
        Inscription ailleurs = Inscription.Creer(autreApprenant.Id, autreSite.Id, tarif, Montant.Creer(10_000m), Le20Mars, 12);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Inscriptions.AddRange(active, terminee, ailleurs);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        InscriptionDepot depot = new(lecture);
        IReadOnlyList<Inscription> duSite = await depot.ListerParSiteAsync(site.Id, CancellationToken.None);
        IReadOnlyList<Inscription> tous = await depot.ListerParSiteAsync(null, CancellationToken.None);

        Assert.Equal(new HashSet<Guid> { active.Id, terminee.Id }, duSite.Select(i => i.Id).ToHashSet());
        Inscription relue = duSite.Single(i => i.Id == active.Id);
        Assert.Equal(2, relue.Echeances.Count);
        Assert.Single(relue.Paiements);
        Assert.Contains(tous, i => i.Id == ailleurs.Id);
    }

    [Fact]
    public async Task Les_apprenants_sont_retrouves_par_leurs_identifiants()
    {
        (_, _, _, Apprenant premier) = await ReferentielAsync();
        (_, _, _, Apprenant second) = await ReferentielAsync();

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        IReadOnlyList<Apprenant> trouves = await new ApprenantDepot(lecture)
            .ListerParIdsAsync([premier.Id, second.Id, Guid.NewGuid()], CancellationToken.None);

        Assert.Equal(new HashSet<Guid> { premier.Id, second.Id }, trouves.Select(a => a.Id).ToHashSet());
    }

    [Fact]
    public async Task Le_nom_de_site_est_compare_sans_tenir_compte_des_majuscules()
    {
        (Site site, _, _, _) = await ReferentielAsync();

        await using ShwoDbContext db = postgres.NouveauContexte();
        SiteDepot depot = new(db);

        Assert.True(await depot.NomExisteAsync($"  {site.Nom.ToUpperInvariant()} ", CancellationToken.None));
        Assert.False(await depot.NomExisteAsync("Kribi", CancellationToken.None));
    }

    [Fact]
    public async Task Un_telephone_est_retrouve_quel_que_soit_son_format_de_saisie()
    {
        await ReferentielAsync();

        await using ShwoDbContext db = postgres.NouveauContexte();
        ApprenantDepot depot = new(db);

        Assert.True(await depot.TelephoneExisteAsync(Telephone.Creer("677-12-34-56"), CancellationToken.None));
    }

    [Fact]
    public async Task La_recherche_trouve_par_nom_sans_majuscules_ou_par_morceau_de_telephone()
    {
        (Site site, _, _, Apprenant aicha) = await ReferentielAsync();
        Apprenant paul = Apprenant.Creer(
            "Nkoulou", "Paul", Telephone.Creer("699 88 77 66"), null, LangueInterface.Francais, site.Id);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Apprenants.Add(paul);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        ApprenantDepot depot = new(lecture);

        IReadOnlyList<Apprenant> parNom = await depot.RechercherAsync("nkou", site.Id, 20, CancellationToken.None);
        IReadOnlyList<Apprenant> parTelephone = await depot.RechercherAsync("699 88", site.Id, 20, CancellationToken.None);
        IReadOnlyList<Apprenant> autreSite = await depot.RechercherAsync("nkou", Guid.NewGuid(), 20, CancellationToken.None);
        IReadOnlyList<Apprenant> joker = await depot.RechercherAsync("%%", site.Id, 20, CancellationToken.None);

        Assert.Equal(paul.Id, Assert.Single(parNom).Id);
        Assert.Equal(paul.Id, Assert.Single(parTelephone).Id);
        Assert.Empty(autreSite);
        Assert.Empty(joker);
        Assert.NotEqual(aicha.Id, parNom[0].Id);
    }

    [Fact]
    public async Task Un_apprenant_archive_est_garde_en_base_mais_sort_de_la_liste_et_de_la_recherche()
    {
        (Site site, _, _, Apprenant aicha) = await ReferentielAsync();
        DateTimeOffset archivage = new(2027, 5, 20, 9, 0, 0, TimeSpan.Zero);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            Apprenant relu = await db.Apprenants.SingleAsync(a => a.Id == aicha.Id);
            relu.Archiver(archivage);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        ApprenantDepot depot = new(lecture);

        Apprenant? archive = await depot.TrouverAsync(aicha.Id, CancellationToken.None);
        Assert.Equal(archivage, archive!.ArchiveLe);
        Assert.Empty(await depot.ListerParSiteAsync(site.Id, CancellationToken.None));
        Assert.Empty(await depot.RechercherAsync("mbarga", site.Id, 20, CancellationToken.None));
    }
}
