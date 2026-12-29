using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// L'onglet Inscriptions : le registre des cours du site, avec ses indicateurs, ses vues, sa recherche et ses pages.
/// </summary>
public class ListerInscriptionsTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();
    private static readonly Guid Anglais = Guid.NewGuid();
    private static readonly Guid Allemand = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();

    // Le 1er juillet 2027 à 10 h, heure de Douala.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 7, 1, 9, 0, 0, TimeSpan.Zero));

    private ListerInscriptions Lister(Guid? siteImpose = null) =>
        new(_apprenants, _inscriptions, _horloge, new FauxPerimetre(siteImpose));

    private Task<PageInscriptionsDto> Page(ListerInscriptionsRequete requete, Guid? siteImpose = null) =>
        Lister(siteImpose).ExecuterAsync(requete);

    // 4 semaines, 25 000 de prix et 10 000 de frais : 35 000 dus.
    private Inscription Inscrire(
        string nom, DateOnly debut, decimal paye = 0m, Guid? site = null, Guid? langue = null, Niveau niveau = Niveau.B1,
        string telephone = "677 11 22 33")
    {
        Apprenant apprenant = Apprenant.Creer(nom, "Aïcha", Telephone.Creer(telephone), null, LangueInterface.Francais, site ?? Akwa);
        _apprenants.Ajouter(apprenant);
        Tarif tarif = Tarif.Creer(langue ?? Anglais, apprenant.SiteId, niveau, Montant.Creer(25_000m));
        Inscription inscription = Inscription.Creer(apprenant.Id, apprenant.SiteId, tarif, Montant.Creer(10_000m), debut, 4);
        if (paye > 0)
        {
            inscription.EnregistrerPaiement(Montant.Creer(paye), ModePaiement.Especes, null, debut);
        }

        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    /// <summary>Un site varié : de quoi remplir chaque indicateur.</summary>
    private void PeuplerAkwa()
    {
        Inscrire("EnCours", new DateOnly(2027, 6, 20), paye: 35_000m);          // finit le 18 juillet
        Inscrire("Bientot", new DateOnly(2027, 6, 10), paye: 35_000m);          // finit le 8 juillet : dans les 14 jours
        Inscrire("Prete", new DateOnly(2027, 5, 1), paye: 35_000m);             // fini le 29 mai, soldé
        Inscrire("Retard", new DateOnly(2027, 5, 1), paye: 10_000m);            // fini le 29 mai, 25 000 dus
        Inscrire("Suspendue", new DateOnly(2027, 6, 20), paye: 10_000m).Suspendre();   // frais réglés : pas en retard
        Inscrire("Terminee", new DateOnly(2027, 1, 4), paye: 35_000m).Terminer(new DateOnly(2027, 2, 1));
        Inscrire("Ailleurs", new DateOnly(2027, 6, 20), site: Bastos);
    }

    [Fact]
    public async Task Une_inscription_annulee_sort_des_chiffres_et_se_retrouve_dans_sa_vue()
    {
        Inscrire("Retard", new DateOnly(2027, 5, 1)).Annuler("Inscrit deux fois", new DateOnly(2027, 5, 2));
        Inscrire("Terminee", new DateOnly(2027, 1, 4), paye: 35_000m).Terminer(new DateOnly(2027, 2, 1));

        PageInscriptionsDto page = await Page(new ListerInscriptionsRequete(Akwa));
        Assert.Equal(["Terminee", "Retard"], page.Lignes.Select(l => l.Nom));
        Assert.Equal((0, 0), (page.Indicateurs.EnCours, page.Indicateurs.EnRetard));

        LigneInscriptionDto annulee = Assert.Single((await Page(new ListerInscriptionsRequete(Akwa, Vue: VueInscriptions.Annulees))).Lignes);
        Assert.Equal((StatutInscription.Annulee, 0m), (annulee.Statut, annulee.ResteAPayer));
        Assert.Equal("Terminee", Assert.Single((await Page(new ListerInscriptionsRequete(Akwa, Vue: VueInscriptions.Terminees))).Lignes).Nom);
    }

    [Fact]
    public async Task Les_indicateurs_comptent_tout_le_site_quels_que_soient_les_filtres()
    {
        PeuplerAkwa();

        PageInscriptionsDto page = await Page(new ListerInscriptionsRequete(Akwa, Texte: "personne"));

        IndicateursInscriptionsDto i = page.Indicateurs;
        Assert.Equal((2, 1, 1, 1, 1), (i.EnCours, i.Suspendues, i.FinissentBientot, i.PretesPourNiveauSuivant, i.EnRetard));
        Assert.Empty(page.Lignes);
    }

    [Theory]
    [InlineData(VueInscriptions.EnCours, new[] { "Bientot", "EnCours" })]
    [InlineData(VueInscriptions.NiveauFini, new[] { "Prete", "Retard" })]
    [InlineData(VueInscriptions.Suspendues, new[] { "Suspendue" })]
    [InlineData(VueInscriptions.FinissentBientot, new[] { "Bientot" })]
    [InlineData(VueInscriptions.PretesPourNiveauSuivant, new[] { "Prete" })]
    [InlineData(VueInscriptions.EnRetard, new[] { "Retard" })]
    [InlineData(VueInscriptions.Terminees, new[] { "Terminee" })]
    public async Task Chaque_vue_garde_ses_inscriptions_et_les_cours_finissent_dans_l_ordre(VueInscriptions vue, string[] noms)
    {
        PeuplerAkwa();

        PageInscriptionsDto page = await Page(new ListerInscriptionsRequete(Akwa, Vue: vue));

        Assert.Equal(noms, page.Lignes.Select(l => l.Nom));
    }

    [Fact]
    public async Task Sans_vue_on_voit_tout_le_site_en_cours_d_abord_puis_suspendues_puis_terminees()
    {
        PeuplerAkwa();

        PageInscriptionsDto page = await Page(new ListerInscriptionsRequete(Akwa));

        Assert.Equal(["Prete", "Retard", "Bientot", "EnCours", "Suspendue", "Terminee"], page.Lignes.Select(l => l.Nom));
    }

    [Fact]
    public async Task Une_ligne_dit_ou_en_est_le_cours_et_l_argent()
    {
        Inscription prete = Inscrire("Prete", new DateOnly(2027, 5, 1), paye: 35_000m);
        Inscrire("Retard", new DateOnly(2027, 5, 1), paye: 10_000m);

        PageInscriptionsDto page = await Page(new ListerInscriptionsRequete(Akwa));

        LigneInscriptionDto ligne = page.Lignes.Single(l => l.Nom == "Prete");
        Assert.Equal(prete.Id, ligne.InscriptionId);
        Assert.Equal((Anglais, Niveau.B1, StatutInscription.Active), (ligne.LangueId, ligne.Niveau, ligne.Statut));
        Assert.Equal((new DateOnly(2027, 5, 1), new DateOnly(2027, 5, 29)), (ligne.DateDebut, ligne.DateFinNiveau));
        Assert.Equal((35_000m, 35_000m, 0m), (ligne.TotalDu, ligne.TotalPaye, ligne.ResteAPayer));
        Assert.Equal((Niveau.B2, true, false), (ligne.NiveauSuivant, ligne.PretePourNiveauSuivant, ligne.EnRetard));
        LigneInscriptionDto retard = page.Lignes.Single(l => l.Nom == "Retard");
        Assert.Equal((25_000m, true, false), (retard.ResteAPayer, retard.EnRetard, retard.PretePourNiveauSuivant));
    }

    [Fact]
    public async Task On_cherche_par_nom_ou_telephone_et_on_filtre_par_langue_et_niveau()
    {
        Inscrire("Mbarga", new DateOnly(2027, 6, 20), telephone: "677 98 76 54");
        Inscrire("Eto", new DateOnly(2027, 6, 20), langue: Allemand, niveau: Niveau.A1, telephone: "699 00 11 22");

        Assert.Equal(["Mbarga"], (await Page(new ListerInscriptionsRequete(Akwa, Texte: "mbar"))).Lignes.Select(l => l.Nom));
        Assert.Equal(["Mbarga"], (await Page(new ListerInscriptionsRequete(Akwa, Texte: "677 98"))).Lignes.Select(l => l.Nom));
        Assert.Equal(["Eto"], (await Page(new ListerInscriptionsRequete(Akwa, LangueId: Allemand))).Lignes.Select(l => l.Nom));
        Assert.Empty((await Page(new ListerInscriptionsRequete(Akwa, LangueId: Allemand, Niveau: Niveau.B1))).Lignes);
    }

    [Fact]
    public async Task La_liste_se_lit_page_par_page()
    {
        for (int i = 0; i < 17; i++)
        {
            Inscrire($"Apprenant{i:00}", new DateOnly(2027, 6, 20));
        }

        PageInscriptionsDto page = await Page(new ListerInscriptionsRequete(Akwa, Page: 2, Taille: 15));

        Assert.Equal((2, 15, 17, 2), (page.Page, page.Taille, page.TotalFiltre, page.NombreDePages));
        Assert.Equal(2, page.Lignes.Count);
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_que_son_site()
    {
        PeuplerAkwa();

        PageInscriptionsDto page = await Page(new ListerInscriptionsRequete(Akwa), siteImpose: Bastos);

        Assert.Equal(["Ailleurs"], page.Lignes.Select(l => l.Nom));
    }
}
