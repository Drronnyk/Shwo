using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Apprenants;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// La liste des apprenants d'un site, page par page, avec recherche, filtres et indicateurs.
/// </summary>
public class ListerApprenantsTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();

    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxInscriptionDepot _inscriptions = new();

    // Le 20 mai 2027.
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 5, 20, 9, 0, 0, TimeSpan.Zero));

    private readonly Tarif _anglaisB1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));
    private readonly Tarif _allemandA1 = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.A1, Montant.Creer(30_000m));

    private ListerApprenants Lister(Guid? siteImpose = null) => new(_apprenants, _inscriptions, _horloge, new FauxPerimetre(siteImpose));

    private Apprenant Ajouter(string nom, string prenom, string telephone, Guid siteId, string? email = null)
    {
        Apprenant apprenant = Apprenant.Creer(nom, prenom, Telephone.Creer(telephone), email, LangueInterface.Francais, siteId);
        _apprenants.Ajouter(apprenant);
        return apprenant;
    }

    private Inscription Inscrire(Apprenant apprenant, Tarif tarif, DateOnly debut, decimal paye = 0m)
    {
        Inscription inscription = Inscription.Creer(apprenant.Id, apprenant.SiteId, tarif, Montant.Creer(10_000m), debut, 4);
        if (paye > 0)
        {
            inscription.EnregistrerPaiement(Montant.Creer(paye), ModePaiement.Especes, null, debut);
        }

        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    private void AjouterBeaucoup(int nombre, Guid siteId)
    {
        for (int i = 0; i < nombre; i++)
        {
            Ajouter($"Nom{i:D3}", "Test", $"677{100_000 + i}", siteId);
        }
    }

    [Fact]
    public async Task La_liste_est_paginee_par_ordre_alphabetique()
    {
        AjouterBeaucoup(40, Akwa);

        PageApprenantsDto page = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Page: 2, Taille: 15));

        Assert.Equal(15, page.Apprenants.Count);
        Assert.Equal("Nom015", page.Apprenants[0].Nom);
        Assert.Equal(2, page.Page);
        Assert.Equal(15, page.Taille);
        Assert.Equal(40, page.TotalFiltre);
        Assert.Equal(3, page.NombreDePages);
    }

    [Fact]
    public async Task Un_client_figure_dans_la_liste_avec_son_etiquette_sans_compter_parmi_les_apprenants()
    {
        Ajouter("Ndongo", "Paul", "677001122", Akwa);
        _apprenants.Ajouter(Apprenant.CreerClient("Éto", "Rose", Telephone.Creer("699887766"), Akwa));

        PageApprenantsDto tous = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa));
        PageApprenantsDto clients = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Situation: SituationApprenant.Client));
        PageApprenantsDto sansInscription = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Situation: SituationApprenant.SansInscription));

        Assert.Equal([("Rose", SituationApprenant.Client), ("Paul", SituationApprenant.SansInscription)], tous.Apprenants.Select(a => (a.Prenom, a.Situation)));
        Assert.Equal(new IndicateursApprenantsDto(1, 0, 0, 1), tous.Indicateurs);
        Assert.Equal("Rose", Assert.Single(clients.Apprenants).Prenom);
        Assert.Equal("Paul", Assert.Single(sansInscription.Apprenants).Prenom);
    }

    [Theory]
    [InlineData(25, 25)]
    [InlineData(50, 50)]
    [InlineData(1000, 15)]
    [InlineData(0, 15)]
    public async Task Seules_les_tailles_15_25_et_50_sont_permises(int demandee, int obtenue)
    {
        AjouterBeaucoup(60, Akwa);

        PageApprenantsDto page = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Taille: demandee));

        Assert.Equal(obtenue, page.Taille);
        Assert.Equal(obtenue, page.Apprenants.Count);
    }

    [Fact]
    public async Task Une_page_trop_loin_renvoie_la_derniere()
    {
        AjouterBeaucoup(20, Akwa);

        PageApprenantsDto page = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Page: 9));

        Assert.Equal(2, page.Page);
        Assert.Equal(5, page.Apprenants.Count);
    }

    [Fact]
    public async Task La_recherche_trouve_par_nom_sans_tenir_compte_des_accents_ni_des_majuscules()
    {
        Ajouter("Mbarga", "Aïcha", "677123456", Akwa);
        Ajouter("Essomba", "Jean", "699887766", Akwa);

        PageApprenantsDto page = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Texte: "AICHA"));

        Assert.Equal("Mbarga", Assert.Single(page.Apprenants).Nom);
    }

    [Fact]
    public async Task La_recherche_trouve_par_telephone_meme_avec_des_espaces()
    {
        Ajouter("Mbarga", "Aïcha", "677123456", Akwa);
        Ajouter("Essomba", "Jean", "699887766", Akwa);

        PageApprenantsDto page = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Texte: "699 88"));

        Assert.Equal("Essomba", Assert.Single(page.Apprenants).Nom);
    }

    [Fact]
    public async Task Le_champ_choisi_limite_la_recherche()
    {
        Ajouter("Mbarga", "Aïcha", "677123456", Akwa, email: "jean.ami@gmail.com");
        Ajouter("Essomba", "Jean", "699887766", Akwa);

        PageApprenantsDto parNom = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Texte: "jean", Champ: ChampRecherche.Nom));
        PageApprenantsDto parEmail = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa, Texte: "jean", Champ: ChampRecherche.Email));

        Assert.Equal("Essomba", Assert.Single(parNom.Apprenants).Nom);
        Assert.Equal("Mbarga", Assert.Single(parEmail.Apprenants).Nom);
    }

    [Fact]
    public async Task Chaque_ligne_dit_la_situation_les_formations_en_cours_et_le_reste_a_payer()
    {
        Apprenant aJour = Ajouter("Abena", "Marie", "677000001", Akwa);
        Apprenant enRetard = Ajouter("Bassa", "Paul", "677000002", Akwa);
        Ajouter("Collins", "Eve", "677000003", Akwa);

        // Inscrite le 1er mai, frais et mai payés : à jour.
        Inscrire(aJour, _anglaisB1, new DateOnly(2027, 5, 1), paye: 35_000m);
        // Inscrit le 1er avril, rien payé : en retard. Son niveau a fini le 29 avril : il ne suit plus de cours.
        Inscrire(enRetard, _allemandA1, new DateOnly(2027, 4, 1));

        PageApprenantsDto page = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa));

        LigneApprenantDto marie = page.Apprenants[0];
        Assert.Equal(SituationApprenant.Inscrit, marie.Situation);
        FormationEnCoursDto formation = Assert.Single(marie.Formations);
        Assert.Equal(_anglaisB1.LangueId, formation.LangueId);
        Assert.Equal(Niveau.B1, formation.Niveau);
        Assert.Equal(0m, marie.ResteAPayer);

        LigneApprenantDto paul = page.Apprenants[1];
        Assert.Equal(SituationApprenant.EnRetard, paul.Situation);
        Assert.True(paul.ResteAPayer > 0);
        Assert.Empty(paul.Formations);

        LigneApprenantDto eve = page.Apprenants[2];
        Assert.Equal(SituationApprenant.SansInscription, eve.Situation);
        Assert.Empty(eve.Formations);

        Assert.Equal(new IndicateursApprenantsDto(Total: 3, Inscrits: 1, EnRetard: 1, SansInscription: 1), page.Indicateurs);
    }

    [Fact]
    public async Task On_filtre_par_situation_et_par_langue_sans_changer_les_indicateurs()
    {
        Apprenant marie = Ajouter("Abena", "Marie", "677000001", Akwa);
        Apprenant paul = Ajouter("Bassa", "Paul", "677000002", Akwa);
        Ajouter("Collins", "Eve", "677000003", Akwa);
        Inscrire(marie, _anglaisB1, new DateOnly(2027, 5, 1), paye: 35_000m);
        Inscrire(paul, _allemandA1, new DateOnly(2027, 4, 1));

        PageApprenantsDto enRetard = await Lister().ExecuterAsync(
            new ListerApprenantsRequete(Akwa, Situation: SituationApprenant.EnRetard));
        PageApprenantsDto anglais = await Lister().ExecuterAsync(
            new ListerApprenantsRequete(Akwa, LangueId: _anglaisB1.LangueId));

        Assert.Equal("Bassa", Assert.Single(enRetard.Apprenants).Nom);
        Assert.Equal("Abena", Assert.Single(anglais.Apprenants).Nom);
        Assert.Equal(3, enRetard.Indicateurs.Total);
        Assert.Equal(1, enRetard.TotalFiltre);
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_que_son_site_quel_que_soit_le_site_demande()
    {
        Ajouter("Mbarga", "Aïcha", "677123456", Akwa);
        Ajouter("Fotso", "Paul", "699887766", Bastos);

        PageApprenantsDto page = await Lister(siteImpose: Akwa).ExecuterAsync(new ListerApprenantsRequete(Bastos));

        Assert.Equal("Mbarga", Assert.Single(page.Apprenants).Nom);
        Assert.Equal(1, page.Indicateurs.Total);
    }

    [Fact]
    public async Task Un_site_sans_apprenant_renvoie_une_page_vide()
    {
        PageApprenantsDto page = await Lister().ExecuterAsync(new ListerApprenantsRequete(Akwa));

        Assert.Empty(page.Apprenants);
        Assert.Equal(1, page.Page);
        Assert.Equal(0, page.NombreDePages);
    }
}
