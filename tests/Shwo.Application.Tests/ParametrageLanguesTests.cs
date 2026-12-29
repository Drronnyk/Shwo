using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Referentiel;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Documents;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>L'onglet Langues : niveaux, ouverture par site, grille des prix, enseignants et chiffres.</summary>
public class ParametrageLanguesTests
{
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 10, 9, 0, 0, TimeSpan.Zero));
    private readonly FauxMembrePersonnelDepot _personnel = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    private readonly FauxDocumentDepot _documents = new();

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Langue _anglais = Langue.Creer("Anglais", "en");

    public ParametrageLanguesTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bastos);
        _langues.Ajouter(_anglais);
    }

    private Tarif Prix(Guid siteId, Niveau niveau, decimal prix)
    {
        Tarif tarif = Tarif.Creer(_anglais.Id, siteId, niveau, Montant.Creer(prix));
        _tarifs.Ajouter(tarif);
        return tarif;
    }

    private DefinirGrilleTarifs Grille() => new(_langues, _sites, _tarifs, _uniteDeTravail);

    // --- Niveaux et sites ---

    [Fact]
    public async Task Les_niveaux_d_une_langue_sont_remplaces_et_sauvegardes()
    {
        Resultat<LangueDto> resultat = await new DefinirNiveauxLangue(_langues, _documents, _uniteDeTravail).ExecuterAsync(
            new DefinirNiveauxLangueCommande(_anglais.Id, [new NiveauLangueDto(Niveau.B1, 16), new NiveauLangueDto(Niveau.A1, 12)]));

        Assert.Equal([(Niveau.A1, 12), (Niveau.B1, 16)], resultat.Valeur!.Niveaux.Select(n => (n.Niveau, n.DureeSemaines)));
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Les_livres_compris_d_un_niveau_se_choisissent_se_gardent_et_se_retirent()
    {
        Document headway = Document.Creer("Headway B1", _anglais.Id, Niveau.B1, Montant.Creer(12_000m));
        _documents.Ajouter(headway);
        DefinirNiveauxLangue definir = new(_langues, _documents, _uniteDeTravail);
        Task<Resultat<LangueDto>> Definir(IReadOnlyList<Guid>? livres) =>
            definir.ExecuterAsync(new DefinirNiveauxLangueCommande(_anglais.Id, [new NiveauLangueDto(Niveau.B1, 16, null, livres)]));

        Assert.Equal([headway.Id], (await Definir([headway.Id, headway.Id])).Valeur!.Niveaux[0].LivresCompris!);
        // Un écran qui ne connaît pas encore ce réglage n'envoie rien : il ne l'efface pas.
        Assert.Equal([headway.Id], (await Definir(null)).Valeur!.Niveaux[0].LivresCompris!);
        Assert.Equal("introuvable", (await Definir([Guid.NewGuid()])).Erreur!.Code);
        Assert.Equal([headway.Id], _anglais.LivresCompris(Niveau.B1));
        Assert.Empty((await Definir([])).Valeur!.Niveaux[0].LivresCompris!);
    }

    [Fact]
    public async Task Une_langue_s_ouvre_et_se_ferme_sur_un_site()
    {
        ChangerOuvertureLangue changer = new(_langues, _sites, _uniteDeTravail);

        await changer.ExecuterAsync(new ChangerOuvertureLangueCommande(_anglais.Id, _akwa.Id, true));
        await changer.ExecuterAsync(new ChangerOuvertureLangueCommande(_anglais.Id, _bastos.Id, true));
        Resultat<LangueDto> resultat = await changer.ExecuterAsync(new ChangerOuvertureLangueCommande(_anglais.Id, _bastos.Id, false));

        Assert.Equal([_akwa.Id], resultat.Valeur!.SitesActifs);
    }

    [Fact]
    public async Task Ouvrir_sur_un_site_inconnu_est_refuse()
    {
        Resultat<LangueDto> resultat = await new ChangerOuvertureLangue(_langues, _sites, _uniteDeTravail)
            .ExecuterAsync(new ChangerOuvertureLangueCommande(_anglais.Id, Guid.NewGuid(), true));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    // --- Grille des prix ---

    [Fact]
    public async Task La_grille_cree_modifie_et_vide_les_cases_en_une_fois()
    {
        Tarif aModifier = Prix(_akwa.Id, Niveau.A1, 20_000m);
        Prix(_akwa.Id, Niveau.A2, 22_000m);
        Tarif intouche = Prix(_bastos.Id, Niveau.A1, 18_000m);

        Resultat<IReadOnlyList<TarifDto>> resultat = await Grille().ExecuterAsync(new DefinirGrilleTarifsCommande(_anglais.Id,
        [
            new CaseGrilleTarifs(_akwa.Id, Niveau.A1, 21_000m),
            new CaseGrilleTarifs(_akwa.Id, Niveau.A2, null),
            new CaseGrilleTarifs(_bastos.Id, Niveau.B1, 25_000m),
        ]));

        Assert.True(resultat.EstSucces);
        Assert.Equal(3, resultat.Valeur!.Count);
        Assert.Equal(Montant.Creer(21_000m), aModifier.Prix);
        Assert.Equal(Montant.Creer(18_000m), intouche.Prix);
        Assert.DoesNotContain(_tarifs.Tarifs, t => t.SiteId == _akwa.Id && t.Niveau == Niveau.A2);
        Assert.Contains(_tarifs.Tarifs, t => t.SiteId == _bastos.Id && t.Niveau == Niveau.B1 && t.Prix == Montant.Creer(25_000m));
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_montant_invalide_ne_touche_pas_la_grille()
    {
        Tarif existant = Prix(_akwa.Id, Niveau.A1, 20_000m);

        await Assert.ThrowsAsync<ArgumentException>(() => Grille().ExecuterAsync(new DefinirGrilleTarifsCommande(_anglais.Id,
        [
            new CaseGrilleTarifs(_akwa.Id, Niveau.A1, 30_000m),
            new CaseGrilleTarifs(_akwa.Id, Niveau.A2, 1_000.5m),
        ])));

        Assert.Equal(Montant.Creer(20_000m), existant.Prix);
        Assert.Single(_tarifs.Tarifs);
    }

    [Fact]
    public async Task Une_grille_avec_un_site_inconnu_ou_une_case_en_double_est_refusee()
    {
        Resultat<IReadOnlyList<TarifDto>> siteInconnu = await Grille().ExecuterAsync(
            new DefinirGrilleTarifsCommande(_anglais.Id, [new CaseGrilleTarifs(Guid.NewGuid(), Niveau.A1, 20_000m)]));
        Resultat<IReadOnlyList<TarifDto>> doublon = await Grille().ExecuterAsync(new DefinirGrilleTarifsCommande(_anglais.Id,
        [
            new CaseGrilleTarifs(_akwa.Id, Niveau.A1, 20_000m),
            new CaseGrilleTarifs(_akwa.Id, Niveau.A1, 21_000m),
        ]));

        Assert.Equal("introuvable", siteInconnu.Erreur!.Code);
        Assert.Equal("saisie-invalide", doublon.Erreur!.Code);
        Assert.Empty(_tarifs.Tarifs);
    }

    // --- Préparation et aperçu ---

    [Fact]
    public void Une_langue_est_prete_sur_un_site_ouvert_quand_chaque_niveau_a_un_prix()
    {
        _anglais.DefinirNiveaux([(Niveau.A1, 12), (Niveau.A2, 12)]);
        _anglais.ActiverSur(_akwa.Id);
        Prix(_akwa.Id, Niveau.A1, 20_000m);

        PreparationSiteDto incomplete = PreparationSiteDto.Evaluer(_anglais, _akwa.Id, _tarifs.Tarifs);
        Prix(_akwa.Id, Niveau.A2, 22_000m);
        PreparationSiteDto prete = PreparationSiteDto.Evaluer(_anglais, _akwa.Id, _tarifs.Tarifs);
        PreparationSiteDto fermee = PreparationSiteDto.Evaluer(_anglais, _bastos.Id, _tarifs.Tarifs);

        Assert.False(incomplete.Prete);
        Assert.Equal([Niveau.A2], incomplete.NiveauxSansTarif);
        Assert.True(prete.Prete);
        Assert.False(fermee.Prete);
        Assert.False(fermee.Ouverte);
    }

    [Fact]
    public void Une_langue_sans_niveau_n_est_jamais_prete()
    {
        _anglais.ActiverSur(_akwa.Id);

        PreparationSiteDto preparation = PreparationSiteDto.Evaluer(_anglais, _akwa.Id, _tarifs.Tarifs);

        Assert.True(preparation.SansNiveau);
        Assert.False(preparation.Prete);
    }

    private Inscription Inscrit(Site site, Niveau niveau, decimal paye)
    {
        Inscription inscription = Inscription.Creer(
            Guid.NewGuid(), site.Id, Tarif.Creer(_anglais.Id, site.Id, niveau, Montant.Creer(20_000m)),
            Montant.Zero, new DateOnly(2027, 3, 1), 3);
        if (paye > 0)
        {
            inscription.EnregistrerPaiement(Montant.Creer(paye), ModePaiement.Especes, null, new DateOnly(2027, 3, 1));
        }

        _inscriptions.Ajouter(inscription);
        return inscription;
    }

    [Fact]
    public async Task L_apercu_compte_les_inscrits_en_cours_et_tout_l_encaisse()
    {
        Inscrit(_akwa, Niveau.A1, 20_000m);
        Inscrit(_bastos, Niveau.A1, 15_000m);
        Inscrit(_akwa, Niveau.B1, 5_000m).Terminer(new DateOnly(2027, 3, 10));

        ApercuLangueDto tous = Assert.Single(await new ApercuLangues(_langues, _sites, _tarifs, _inscriptions, FauxPerimetre.Tous, _horloge)
            .ExecuterAsync(null));
        ApercuLangueDto akwa = Assert.Single(await new ApercuLangues(_langues, _sites, _tarifs, _inscriptions, FauxPerimetre.Tous, _horloge)
            .ExecuterAsync(_akwa.Id));

        Assert.Equal(2, tous.Inscrits);
        Assert.Equal(40_000m, tous.Encaisse);
        Assert.Equal(2, tous.Sites.Count);
        Assert.Equal(1, akwa.Inscrits);
        Assert.Equal(25_000m, akwa.Encaisse);
        Assert.Equal(_akwa.Id, Assert.Single(akwa.Sites).SiteId);
    }

    [Fact]
    public async Task Une_secretaire_ne_voit_que_son_site_meme_si_elle_en_demande_un_autre()
    {
        Inscrit(_akwa, Niveau.A1, 20_000m);
        Inscrit(_bastos, Niveau.A1, 15_000m);

        ApercuLangueDto apercu = Assert.Single(await new ApercuLangues(
            _langues, _sites, _tarifs, _inscriptions, new FauxPerimetre(_akwa.Id), _horloge).ExecuterAsync(_bastos.Id));

        Assert.Equal(20_000m, apercu.Encaisse);
        Assert.Equal(_akwa.Id, Assert.Single(apercu.Sites).SiteId);
    }

    [Fact]
    public async Task Les_statistiques_detaillent_par_niveau_et_par_site()
    {
        Inscrit(_akwa, Niveau.A1, 20_000m);
        Inscrit(_akwa, Niveau.A1, 10_000m);
        Inscrit(_bastos, Niveau.B1, 15_000m);

        StatistiquesLangueDto stats = (await new StatistiquesLangue(_langues, _sites, _inscriptions, FauxPerimetre.Tous, _horloge)
            .ExecuterAsync(_anglais.Id, null)).Valeur!;

        Assert.Equal(new ChiffresDto(3, 45_000m), stats.Total);
        Assert.Equal(6, stats.ParNiveau.Count);
        Assert.Equal(new ChiffresNiveauDto(Niveau.A1, 2, 30_000m), stats.ParNiveau[0]);
        Assert.Equal(new ChiffresNiveauDto(Niveau.B1, 1, 15_000m), stats.ParNiveau[2]);
        Assert.Contains(new ChiffresSiteDto(_bastos.Id, 1, 15_000m), stats.ParSite);
    }

    [Fact]
    public async Task Les_statistiques_d_une_langue_inconnue_sont_introuvables()
    {
        Resultat<StatistiquesLangueDto> resultat = await new StatistiquesLangue(_langues, _sites, _inscriptions, FauxPerimetre.Tous, _horloge)
            .ExecuterAsync(Guid.NewGuid(), null);

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    // --- Enseignants ---

    private MembrePersonnel Enseignant(string nom, Site site, params Guid[] langues)
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            nom, "Paul", Telephone.Creer("677123456"), null, RolePersonnel.Enseignant, site.Id, langues,
            new DateTimeOffset(2027, 1, 1, 8, 0, 0, TimeSpan.Zero));
        _personnel.Ajouter(membre);
        return membre;
    }

    [Fact]
    public async Task Les_enseignants_d_une_langue_sont_listes_avec_leurs_niveaux()
    {
        Langue allemand = Langue.Creer("Allemand", "de");
        _langues.Ajouter(allemand);
        _anglais.DefinirNiveaux([(Niveau.A1, 12), (Niveau.B1, 12)]);
        MembrePersonnel fouda = Enseignant("Fouda", _akwa, _anglais.Id);
        fouda.DefinirNiveaux(_anglais.Id, [Niveau.B1]);
        Enseignant("Abega", _bastos, _anglais.Id, allemand.Id);
        Enseignant("Ze", _akwa, allemand.Id);

        IReadOnlyList<EnseignantLangueDto> tous = (await new ListerEnseignantsLangue(_langues, _personnel, FauxPerimetre.Tous)
            .ExecuterAsync(_anglais.Id)).Valeur!;
        IReadOnlyList<EnseignantLangueDto> akwa = (await new ListerEnseignantsLangue(_langues, _personnel, new FauxPerimetre(_akwa.Id))
            .ExecuterAsync(_anglais.Id)).Valeur!;

        Assert.Equal(["Abega", "Fouda"], tous.Select(e => e.Nom));
        Assert.Empty(tous[0].Niveaux);
        Assert.Equal([Niveau.B1], tous[1].Niveaux);
        Assert.Equal("Fouda", Assert.Single(akwa).Nom);
    }

    [Fact]
    public async Task Le_directeur_precise_les_niveaux_d_un_enseignant()
    {
        _anglais.DefinirNiveaux([(Niveau.A1, 12), (Niveau.A2, 12)]);
        MembrePersonnel fouda = Enseignant("Fouda", _akwa, _anglais.Id);

        Resultat<EnseignantLangueDto> resultat = await new DefinirNiveauxEnseignant(_langues, _personnel, _uniteDeTravail)
            .ExecuterAsync(new DefinirNiveauxEnseignantCommande(_anglais.Id, fouda.Id, [Niveau.A2]));

        Assert.Equal([Niveau.A2], resultat.Valeur!.Niveaux);
        Assert.Equal([Niveau.A2], fouda.NiveauxPour(_anglais.Id));
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_niveau_que_la_langue_ne_propose_pas_est_refuse_pour_un_enseignant()
    {
        _anglais.DefinirNiveaux([(Niveau.A1, 12)]);
        MembrePersonnel fouda = Enseignant("Fouda", _akwa, _anglais.Id);

        Resultat<EnseignantLangueDto> resultat = await new DefinirNiveauxEnseignant(_langues, _personnel, _uniteDeTravail)
            .ExecuterAsync(new DefinirNiveauxEnseignantCommande(_anglais.Id, fouda.Id, [Niveau.C1]));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
        Assert.Empty(fouda.NiveauxEnseignes);
    }

    [Fact]
    public async Task Un_membre_qui_n_enseigne_pas_la_langue_est_introuvable()
    {
        Langue allemand = Langue.Creer("Allemand", "de");
        _langues.Ajouter(allemand);
        MembrePersonnel ze = Enseignant("Ze", _akwa, allemand.Id);

        Resultat<EnseignantLangueDto> resultat = await new DefinirNiveauxEnseignant(_langues, _personnel, _uniteDeTravail)
            .ExecuterAsync(new DefinirNiveauxEnseignantCommande(_anglais.Id, ze.Id, []));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    // --- Frais d'inscription de la langue ---

    [Fact]
    public async Task Les_frais_d_inscription_d_une_langue_sont_modifies()
    {
        Resultat<LangueDto> resultat = await new ModifierLangue(_langues, _uniteDeTravail)
            .ExecuterAsync(new ModifierLangueCommande(_anglais.Id, "Anglais", null, null, null, 15_000m));

        Assert.Equal(15_000m, resultat.Valeur!.FraisInscription);
        Assert.Equal(Montant.Creer(15_000m), _anglais.FraisInscription);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }
}
