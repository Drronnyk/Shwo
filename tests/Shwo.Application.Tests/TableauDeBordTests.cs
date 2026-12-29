using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.TableauDeBord;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Domain.Ventes;

namespace Shwo.Application.Tests;

/// <summary>
/// Le tableau de bord d'un site sur une période (mois, trimestre, année) : recettes, modes de paiement,
/// impayés, inscriptions, langues. Le directeur choisit le site ; la secrétaire voit le sien.
/// </summary>
public class TableauDeBordTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxVenteComptoirDepot _ventes = new();

    // Le 20 mai 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    private static readonly Guid Anglais = Guid.NewGuid();
    private static readonly Guid Allemand = Guid.NewGuid();

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");

    public TableauDeBordTests()
    {
        _sites.Ajouter(_bastos);
        _sites.Ajouter(_akwa);
    }

    private ObtenirTableauDeBord CasDUsage(Guid? siteImpose = null) =>
        new(_sites, _inscriptions, _ventes, _horloge, new FauxPerimetre(siteImpose));

    private Task<Resultat<TableauDeBordDto>> Obtenir(
        Guid? siteId, PeriodeTableau periode = PeriodeTableau.Mois, DateOnly? date = null, Guid? siteImpose = null) =>
        CasDUsage(siteImpose).ExecuterAsync(new TableauDeBordRequete(siteId, periode, date));

    // Niveau à 25 000 en 4 semaines, frais d'inscription 10 000.
    private Inscription Inscrire(Site site, DateOnly debut, Guid? langueId = null, Guid? apprenantId = null)
    {
        Tarif tarif = Tarif.Creer(langueId ?? Anglais, site.Id, Niveau.B1, Montant.Creer(25_000m));
        Inscription inscription = Inscription.Creer(
            apprenantId ?? Guid.NewGuid(), site.Id, tarif, Montant.Creer(10_000m), debut, 4);
        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    private static Paiement Payer(Inscription inscription, decimal montant, ModePaiement mode, DateOnly date) =>
        inscription.EnregistrerPaiement(
            Montant.Creer(montant), mode, mode == ModePaiement.Especes ? null : $"REF-{Guid.NewGuid():N}"[..12], date);

    // ---------- Période ----------

    [Theory]
    [InlineData(PeriodeTableau.Mois, "2027-05-01", "2027-05-31")]
    [InlineData(PeriodeTableau.Trimestre, "2027-04-01", "2027-06-30")]
    [InlineData(PeriodeTableau.Annee, "2027-01-01", "2027-12-31")]
    public async Task La_periode_englobe_le_jour_demande(PeriodeTableau periode, string debut, string fin)
    {
        TableauDeBordDto tableau = (await Obtenir(_akwa.Id, periode)).Valeur!;

        Assert.Equal(periode, tableau.Periode);
        Assert.Equal(DateOnly.Parse(debut), tableau.Debut);
        Assert.Equal(DateOnly.Parse(fin), tableau.Fin);
        Assert.Equal(new DateOnly(2027, 5, 20), tableau.Date);
    }

    [Fact]
    public async Task Sans_date_c_est_aujourd_hui_a_Douala()
    {
        // Le 31 mai à 23 h 30 UTC, il est déjà le 1er juin à Douala.
        _horloge.SetUtcNow(new DateTimeOffset(2027, 5, 31, 23, 30, 0, TimeSpan.Zero));

        TableauDeBordDto tableau = (await Obtenir(_akwa.Id)).Valeur!;

        Assert.Equal(new DateOnly(2027, 6, 1), tableau.Debut);
    }

    [Theory]
    [InlineData("1999-12-31")]
    [InlineData("2029-01-01")]
    public async Task Une_date_invraisemblable_est_refusee(string date)
    {
        Resultat<TableauDeBordDto> resultat = await Obtenir(_akwa.Id, date: DateOnly.Parse(date));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Une_inscription_annulee_ne_compte_ni_dans_les_nouvelles_ni_dans_les_terminees()
    {
        Inscription erreur = Inscrire(_akwa, new DateOnly(2027, 5, 3));
        erreur.Terminer(new DateOnly(2027, 5, 4));
        erreur.Annuler("Inscrit deux fois", new DateOnly(2027, 5, 4));

        TableauDeBordDto tableau = (await Obtenir(_akwa.Id)).Valeur!;

        Assert.Equal((0, 0, 0), (tableau.Effectifs.NouvellesInscriptions, tableau.Effectifs.Actives, tableau.Effectifs.TermineesSurLaPeriode));
        Assert.All(tableau.Evolution, m => Assert.Equal(0, m.NouvellesInscriptions));
    }

    // ---------- Recettes ----------

    [Fact]
    public async Task Les_recettes_de_la_periode_sont_comptees_par_mode_pour_le_site_choisi()
    {
        Inscription aicha = Inscrire(_akwa, new DateOnly(2027, 4, 2));
        Payer(aicha, 35_000m, ModePaiement.Especes, new DateOnly(2027, 4, 2));      // avril : mois précédent
        Payer(aicha, 15_000m, ModePaiement.OrangeMoney, new DateOnly(2027, 5, 2));
        Paiement errone = Payer(aicha, 50_000m, ModePaiement.Especes, new DateOnly(2027, 5, 3));
        aicha.AnnulerPaiement(errone.Id, "Montant mal saisi");
        Payer(aicha, 10_000m, ModePaiement.MtnMobileMoney, new DateOnly(2027, 5, 31));
        Payer(aicha, 5_000m, ModePaiement.VirementBancaire, new DateOnly(2027, 5, 31));
        Inscription paul = Inscrire(_bastos, new DateOnly(2027, 5, 1));
        Payer(paul, 20_000m, ModePaiement.Especes, new DateOnly(2027, 5, 1));       // autre site

        FinancesDto finances = (await Obtenir(_akwa.Id)).Valeur!.Finances;

        Assert.Equal(30_000m, finances.Recettes);
        Assert.Equal(3, finances.NombrePaiements);
        Assert.Equal(0m, finances.Especes);
        Assert.Equal(15_000m, finances.OrangeMoney);
        Assert.Equal(10_000m, finances.MtnMobileMoney);
        Assert.Equal(5_000m, finances.VirementBancaire);
        Assert.Equal(35_000m, finances.RecettesPeriodePrecedente);
    }

    [Fact]
    public async Task Les_documents_vendus_comptent_dans_l_encaisse_a_part_des_cours()
    {
        DateOnly mai = new(2027, 5, 4);
        Inscription aicha = Inscrire(_akwa, new DateOnly(2027, 5, 3));
        Payer(aicha, 20_000m, ModePaiement.Especes, mai);
        aicha.VendreDocument(Guid.NewGuid(), "Headway B1", Montant.Creer(12_000m), 1, ModePaiement.OrangeMoney, "OM-1", mai);
        aicha.AnnulerVente(
            aicha.VendreDocument(Guid.NewGuid(), "Cahier", Montant.Creer(3_000m), 1, ModePaiement.Especes, null, mai).Id, "Rendu");
        // L'inscription annulée ne compte plus, mais le livre acheté à part a bien été payé.
        Inscription annulee = Inscrire(_akwa, new DateOnly(2027, 5, 3));
        annulee.VendreDocument(Guid.NewGuid(), "Headway B1", Montant.Creer(12_000m), 1, ModePaiement.Especes, null, mai);
        annulee.Annuler("Erreur", mai);
        Apprenant client = Apprenant.Creer("Eto", "Paul", Telephone.Creer("677001122"), null, LangueInterface.Francais, _akwa.Id);
        _ventes.Ajouter(VenteComptoir.Creer(client, _akwa.Id, Guid.NewGuid(), "Menschen", Montant.Creer(8_000m), 2, ModePaiement.Especes, null, mai));
        _ventes.Ajouter(VenteComptoir.Creer(client, _bastos.Id, Guid.NewGuid(), "Menschen", Montant.Creer(8_000m), 1, ModePaiement.Especes, null, mai));

        TableauDeBordDto tableau = (await Obtenir(_akwa.Id)).Valeur!;

        Assert.Equal((60_000m, 20_000m, 40_000m), (tableau.Finances.Recettes, tableau.Finances.Cours, tableau.Finances.Documents));
        Assert.Equal((48_000m, 12_000m, 4), (tableau.Finances.Especes, tableau.Finances.OrangeMoney, tableau.Finances.NombrePaiements));
        Assert.Equal(60_000m, tableau.Evolution[^1].Recettes);
        Assert.Equal([60_000m, 8_000m], tableau.ParSite!.Select(s => s.Recettes));
    }

    [Fact]
    public async Task La_periode_precedente_d_un_trimestre_est_le_trimestre_d_avant()
    {
        Inscription aicha = Inscrire(_akwa, new DateOnly(2027, 1, 10));
        Payer(aicha, 12_000m, ModePaiement.Especes, new DateOnly(2027, 3, 31));
        Payer(aicha, 8_000m, ModePaiement.Especes, new DateOnly(2027, 4, 1));

        FinancesDto finances = (await Obtenir(_akwa.Id, PeriodeTableau.Trimestre)).Valeur!.Finances;

        Assert.Equal(8_000m, finances.Recettes);
        Assert.Equal(12_000m, finances.RecettesPeriodePrecedente);
    }

    [Fact]
    public async Task L_evolution_montre_les_douze_mois_qui_finissent_avec_la_periode()
    {
        Inscription aicha = Inscrire(_akwa, new DateOnly(2026, 6, 15));
        Payer(aicha, 5_000m, ModePaiement.Especes, new DateOnly(2026, 6, 15));
        Payer(aicha, 7_000m, ModePaiement.Especes, new DateOnly(2027, 5, 2));
        Inscrire(_akwa, new DateOnly(2027, 5, 10));

        IReadOnlyList<MoisDto> evolution = (await Obtenir(_akwa.Id)).Valeur!.Evolution;

        Assert.Equal(12, evolution.Count);
        Assert.Equal((2026, 6), (evolution[0].Annee, evolution[0].Mois));
        Assert.Equal((2027, 5), (evolution[^1].Annee, evolution[^1].Mois));
        Assert.Equal(5_000m, evolution[0].Recettes);
        Assert.Equal(1, evolution[0].NouvellesInscriptions);
        Assert.Equal(7_000m, evolution[^1].Recettes);
        Assert.Equal(1, evolution[^1].NouvellesInscriptions);
        Assert.Equal(12_000m, evolution.Sum(m => m.Recettes));
    }

    [Fact]
    public async Task L_evolution_d_une_annee_va_de_janvier_a_decembre()
    {
        IReadOnlyList<MoisDto> evolution = (await Obtenir(_akwa.Id, PeriodeTableau.Annee)).Valeur!.Evolution;

        Assert.Equal((2027, 1), (evolution[0].Annee, evolution[0].Mois));
        Assert.Equal((2027, 12), (evolution[^1].Annee, evolution[^1].Mois));
    }

    // ---------- Impayés ----------

    [Fact]
    public async Task Les_impayes_sont_ceux_du_jour_separes_entre_frais_et_cours()
    {
        // Début le 20 mars, niveau fini le 17 avril, rien payé : frais (10 000) et niveau (25 000) en retard.
        Inscrire(_akwa, new DateOnly(2027, 3, 20));
        // Début le 10 mai, rien payé : les frais seuls sont en retard (niveau pas encore fini).
        Inscrire(_akwa, new DateOnly(2027, 5, 10));
        // Un autre site ne compte pas.
        Inscrire(_bastos, new DateOnly(2027, 3, 20));

        ImpayesTableauDto impayes = (await Obtenir(_akwa.Id)).Valeur!.Impayes;

        Assert.Equal(45_000m, impayes.Montant);
        Assert.Equal(2, impayes.Dossiers);
        Assert.Equal(20_000m, impayes.Frais);
        Assert.Equal(25_000m, impayes.Cours);
    }

    // ---------- Inscriptions ----------

    [Fact]
    public async Task Les_inscriptions_comptent_les_nouvelles_de_la_periode_et_les_statuts_du_jour()
    {
        Inscrire(_akwa, new DateOnly(2027, 4, 28));                                 // avril : précédente
        Inscription mai = Inscrire(_akwa, new DateOnly(2027, 5, 2));               // finit le 30 mai : bientôt
        Inscription suspendue = Inscrire(_akwa, new DateOnly(2027, 5, 15));
        suspendue.Suspendre();
        Inscription terminee = Inscrire(_akwa, new DateOnly(2027, 3, 1));
        terminee.Terminer(new DateOnly(2027, 5, 5));                               // terminée dans le mois
        Inscription termineeAvant = Inscrire(_akwa, new DateOnly(2027, 1, 4));
        termineeAvant.Terminer(new DateOnly(2027, 2, 1));                           // hors période

        EffectifsDto effectifs = (await Obtenir(_akwa.Id)).Valeur!.Effectifs;

        Assert.Equal(2, effectifs.NouvellesInscriptions);
        Assert.Equal(1, effectifs.NouvellesPeriodePrecedente);
        Assert.Equal(2, effectifs.Actives);
        Assert.Equal(1, effectifs.Suspendues);
        Assert.Equal(1, effectifs.TermineesSurLaPeriode);
        Assert.Equal(2, effectifs.FinissentBientot);   // le 26 et le 30 mai, dans les 14 jours
        Assert.Equal(mai.DateFinNiveau, new DateOnly(2027, 5, 30));
    }

    [Fact]
    public async Task Un_apprenant_inscrit_a_deux_langues_compte_une_fois_parmi_les_apprenants_actifs()
    {
        Guid aicha = Guid.NewGuid();
        Inscrire(_akwa, new DateOnly(2027, 5, 2), Anglais, aicha);
        Inscrire(_akwa, new DateOnly(2027, 5, 2), Allemand, aicha);
        Inscrire(_akwa, new DateOnly(2027, 5, 2), Allemand);

        TableauDeBordDto tableau = (await Obtenir(_akwa.Id)).Valeur!;

        Assert.Equal(3, tableau.Effectifs.Actives);
        Assert.Equal(2, tableau.Effectifs.ApprenantsActifs);
        Assert.Equal([(Allemand, 2), (Anglais, 1)], tableau.ParLangue.Select(l => (l.LangueId, l.Actives)));
    }

    // ---------- Sites ----------

    [Fact]
    public async Task Le_directeur_compare_tous_les_sites_tries_par_nom()
    {
        Inscription aicha = Inscrire(_akwa, new DateOnly(2027, 5, 2));
        Payer(aicha, 15_000m, ModePaiement.Especes, new DateOnly(2027, 5, 2));
        Inscrire(_bastos, new DateOnly(2027, 5, 3));
        Inscrire(_bastos, new DateOnly(2027, 5, 4));

        TableauDeBordDto tableau = (await Obtenir(_akwa.Id)).Valeur!;

        Assert.NotNull(tableau.ParSite);
        Assert.Equal(["Akwa", "Bastos"], tableau.ParSite.Select(s => s.Nom));
        Assert.Equal([1, 2], tableau.ParSite.Select(s => s.ApprenantsActifs));
        Assert.Equal([15_000m, 0m], tableau.ParSite.Select(s => s.Recettes));
    }

    [Fact]
    public async Task Sans_site_le_directeur_voit_tous_les_sites_additionnes()
    {
        Inscrire(_akwa, new DateOnly(2027, 5, 2));
        Inscrire(_bastos, new DateOnly(2027, 5, 3));

        TableauDeBordDto tableau = (await Obtenir(null)).Valeur!;

        Assert.Null(tableau.SiteId);
        Assert.Equal(2, tableau.Effectifs.NouvellesInscriptions);
    }

    [Fact]
    public async Task Une_secretaire_voit_son_site_meme_si_elle_en_demande_un_autre_et_sans_comparaison()
    {
        Inscrire(_akwa, new DateOnly(2027, 5, 2));
        Inscrire(_bastos, new DateOnly(2027, 5, 3));
        Inscrire(_bastos, new DateOnly(2027, 5, 4));

        TableauDeBordDto tableau = (await Obtenir(_bastos.Id, siteImpose: _akwa.Id)).Valeur!;

        Assert.Equal(_akwa.Id, tableau.SiteId);
        Assert.Equal(1, tableau.Effectifs.NouvellesInscriptions);
        Assert.Null(tableau.ParSite);
    }
}
