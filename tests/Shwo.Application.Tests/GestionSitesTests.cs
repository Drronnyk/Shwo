using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Sites;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// L'onglet Sites : les informations d'un site (coordonnées, responsable, horaires), sa fermeture et sa réouverture,
/// et l'aperçu de chaque site (effectifs et personnel).
/// </summary>
public class GestionSitesTests
{
    private static readonly DateTimeOffset Arrivee = new(2026, 9, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly FauxSiteDepot _sites = new();
    private readonly FauxMembrePersonnelDepot _membres = new();
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");

    public GestionSitesTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bastos);
    }

    private static readonly IReadOnlyList<HoraireDto> Semaine =
    [
        new(DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(13, 0)),
        new(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0)),
    ];

    private MembrePersonnel Membre(RolePersonnel role, Guid? siteId)
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            "Ngo", "Esther", Telephone.Creer("677000111"), null, role, siteId,
            role == RolePersonnel.Enseignant ? [Guid.NewGuid()] : [], Arrivee);
        _membres.Ajouter(membre);
        return membre;
    }

    private ModifierSite Modifier() => new(_sites, _membres, _uniteDeTravail);

    private ChangerEtatSite Etat() => new(_sites, _uniteDeTravail, FauxForfait.SansLimite());

    // ---------- Création et modification ----------

    [Fact]
    public async Task Un_site_se_cree_avec_son_adresse_son_telephone_et_ses_horaires()
    {
        Resultat<Guid> resultat = await new CreerSite(_sites, _uniteDeTravail, FauxForfait.SansLimite()).ExecuterAsync(
            new CreerSiteCommande("Bonapriso", "Douala", "Rue Njo-Njo", "233 42 00 00", Semaine));

        Site site = _sites.Sites.Single(s => s.Id == resultat.Valeur);
        Assert.Equal(("Rue Njo-Njo", Telephone.Creer("233420000")), (site.Adresse, site.Telephone));
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Saturday], site.Horaires.Select(h => h.Jour));
        Assert.True(site.Actif);
    }

    [Fact]
    public async Task Modifier_un_site_remplace_ses_informations_et_les_renvoie()
    {
        MembrePersonnel esther = Membre(RolePersonnel.Secretaire, _akwa.Id);

        SiteDto site = (await Modifier().ExecuterAsync(new ModifierSiteCommande(
            _akwa.Id, "Akwa Nord", "Douala", "Rue Joss", "233 42 00 00", esther.Id, Semaine))).Valeur!;

        Assert.Equal(("Akwa Nord", "Rue Joss", "+237233420000", esther.Id), (site.Nom, site.Adresse, site.Telephone, site.ResponsableId));
        Assert.Equal(
            [new HoraireDto(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0)), new HoraireDto(DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(13, 0))],
            site.Horaires);
        Assert.True(site.Actif);
    }

    [Fact]
    public async Task Sans_coordonnees_ni_horaires_la_modification_les_efface()
    {
        await Modifier().ExecuterAsync(new ModifierSiteCommande(_akwa.Id, "Akwa", "Douala", "Rue Joss", "233420000", null, Semaine));

        SiteDto site = (await Modifier().ExecuterAsync(new ModifierSiteCommande(_akwa.Id, "Akwa", "Douala"))).Valeur!;

        Assert.Equal((null, null), (site.Adresse, site.Telephone));
        Assert.Empty(site.Horaires!);
    }

    [Fact]
    public async Task Le_responsable_est_un_membre_actif_de_ce_site_ou_un_directeur()
    {
        MembrePersonnel directeur = Membre(RolePersonnel.Directeur, null);
        MembrePersonnel ailleurs = Membre(RolePersonnel.Secretaire, _bastos.Id);

        Assert.True((await Modifier().ExecuterAsync(
            new ModifierSiteCommande(_akwa.Id, "Akwa", "Douala", ResponsableId: directeur.Id))).EstSucces);

        Resultat<SiteDto> autreSite = await Modifier().ExecuterAsync(
            new ModifierSiteCommande(_akwa.Id, "Akwa", "Douala", ResponsableId: ailleurs.Id));
        Assert.Equal("saisie-invalide", autreSite.Erreur!.Code);
        Assert.Equal(directeur.Id, _akwa.ResponsableId);

        Resultat<SiteDto> inconnu = await Modifier().ExecuterAsync(
            new ModifierSiteCommande(_akwa.Id, "Akwa", "Douala", ResponsableId: Guid.NewGuid()));
        Assert.Equal("introuvable", inconnu.Erreur!.Code);
    }

    [Fact]
    public async Task Un_membre_parti_ne_peut_pas_devenir_responsable()
    {
        MembrePersonnel parti = Membre(RolePersonnel.Secretaire, _akwa.Id);
        parti.Desactiver();

        Resultat<SiteDto> resultat = await Modifier().ExecuterAsync(
            new ModifierSiteCommande(_akwa.Id, "Akwa", "Douala", ResponsableId: parti.Id));

        Assert.Equal("saisie-invalide", resultat.Erreur!.Code);
    }

    // ---------- Localisation : pays, ville, point sur la carte ----------

    private static readonly PositionDto CentreDAkwa = new(4.0511m, 9.7021m);

    private Task<Resultat<SiteDto>> LocaliserAsync(Guid siteId, string pays, string ville, PositionDto? position) =>
        new LocaliserSite(_sites, _uniteDeTravail).ExecuterAsync(new LocaliserSiteCommande(siteId, pays, ville, position));

    [Fact]
    public async Task Un_site_se_cree_au_Cameroun_ou_dans_le_pays_choisi()
    {
        CreerSite creer = new(_sites, _uniteDeTravail, FauxForfait.SansLimite());

        await creer.ExecuterAsync(new CreerSiteCommande("Bonapriso", "Douala"));
        await creer.ExecuterAsync(new CreerSiteCommande("Plateau", "Dakar", Pays: "SN"));

        Assert.Equal("CM", _sites.Sites.Single(s => s.Nom == "Bonapriso").Pays);
        Assert.Equal("SN", _sites.Sites.Single(s => s.Nom == "Plateau").Pays);
    }

    [Fact]
    public async Task Un_site_se_localise_puis_se_retire_de_la_carte()
    {
        SiteDto place = (await LocaliserAsync(_akwa.Id, "GA", "Libreville", CentreDAkwa)).Valeur!;
        Assert.Equal(("GA", "Libreville", CentreDAkwa), (place.Pays, place.Ville, place.Position));

        SiteDto retire = (await LocaliserAsync(_akwa.Id, "GA", "Libreville", null)).Valeur!;
        Assert.Null(retire.Position);
        Assert.Equal(2, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Modifier_les_informations_d_un_site_garde_son_pays_et_sa_position()
    {
        await LocaliserAsync(_akwa.Id, "GA", "Libreville", CentreDAkwa);

        SiteDto site = (await Modifier().ExecuterAsync(new ModifierSiteCommande(_akwa.Id, "Akwa Nord", "Libreville"))).Valeur!;

        Assert.Equal(("GA", CentreDAkwa), (site.Pays, site.Position));
    }

    [Fact]
    public async Task Une_position_impossible_laisse_l_ancienne_localisation_en_place()
    {
        await LocaliserAsync(_akwa.Id, "CM", "Douala", CentreDAkwa);

        await Assert.ThrowsAsync<ArgumentException>(() => LocaliserAsync(_akwa.Id, "GA", "Libreville", new PositionDto(97m, 9m)));

        Assert.Equal(("CM", "Douala", PositionGeographique.Creer(4.0511m, 9.7021m)), (_akwa.Pays, _akwa.Ville, _akwa.Position));
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_site_inconnu_ne_se_localise_pas()
    {
        Assert.Equal("introuvable", (await LocaliserAsync(Guid.NewGuid(), "CM", "Douala", null)).Erreur!.Code);
    }

    // ---------- Fermeture ----------

    [Fact]
    public async Task Fermer_puis_rouvrir_un_site()
    {
        SiteDto ferme = (await Etat().FermerAsync(_bastos.Id)).Valeur!;
        Assert.False(ferme.Actif);
        Assert.False(_bastos.Actif);

        SiteDto rouvert = (await Etat().RouvrirAsync(_bastos.Id)).Valeur!;
        Assert.True(rouvert.Actif);
        Assert.Equal(2, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Le_dernier_site_ouvert_ne_peut_pas_etre_ferme()
    {
        await Etat().FermerAsync(_bastos.Id);

        Resultat<SiteDto> resultat = await Etat().FermerAsync(_akwa.Id);

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("au moins un site", resultat.Erreur.Message);
        Assert.True(_akwa.Actif);
    }

    [Fact]
    public async Task Un_site_inconnu_est_introuvable()
    {
        Assert.Equal("introuvable", (await Etat().FermerAsync(Guid.NewGuid())).Erreur!.Code);
        Assert.Equal("introuvable", (await Modifier().ExecuterAsync(new ModifierSiteCommande(Guid.NewGuid(), "X", "Y"))).Erreur!.Code);
    }

    // ---------- Aperçu ----------

    [Fact]
    public async Task L_apercu_compte_par_site_les_apprenants_les_inscriptions_et_le_personnel()
    {
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), _akwa.Id, Niveau.B1, Montant.Creer(75_000m));
        Guid aicha = Guid.NewGuid();
        _inscriptions.Ajouter(Inscription.Creer(aicha, _akwa.Id, tarif, Montant.Zero, new DateOnly(2026, 12, 1), 12));
        _inscriptions.Ajouter(Inscription.Creer(aicha, _akwa.Id, tarif, Montant.Zero, new DateOnly(2026, 12, 1), 12));
        // Fini depuis novembre sans avoir été terminé : ce n'est plus un cours suivi.
        _inscriptions.Ajouter(Inscription.Creer(Guid.NewGuid(), _akwa.Id, tarif, Montant.Zero, new DateOnly(2026, 9, 1), 12));
        Inscription suspendue = Inscription.Creer(Guid.NewGuid(), _akwa.Id, tarif, Montant.Zero, new DateOnly(2026, 12, 1), 12);
        suspendue.Suspendre();
        _inscriptions.Ajouter(suspendue);
        MembrePersonnel esther = Membre(RolePersonnel.Secretaire, _akwa.Id);
        Membre(RolePersonnel.Enseignant, _akwa.Id);
        Membre(RolePersonnel.Enseignant, _akwa.Id).Desactiver();
        Membre(RolePersonnel.Directeur, null);
        _akwa.DefinirResponsable(esther.Id);

        IReadOnlyList<ApercuSiteDto> apercu = await new ApercuSites(
            _sites, _inscriptions, _membres, new FakeTimeProvider(new DateTimeOffset(2027, 1, 10, 9, 0, 0, TimeSpan.Zero))).ExecuterAsync();

        ApercuSiteDto akwa = apercu.Single(a => a.SiteId == _akwa.Id);
        Assert.Equal((1, 2, 1, 1), (akwa.ApprenantsActifs, akwa.InscriptionsEnCours, akwa.Secretaires, akwa.Enseignants));
        Assert.Equal("Esther Ngo", akwa.Responsable);
        ApercuSiteDto bastos = apercu.Single(a => a.SiteId == _bastos.Id);
        Assert.Equal((0, 0, 0, 0, (string?)null), (bastos.ApprenantsActifs, bastos.InscriptionsEnCours, bastos.Secretaires, bastos.Enseignants, bastos.Responsable));
    }
}
