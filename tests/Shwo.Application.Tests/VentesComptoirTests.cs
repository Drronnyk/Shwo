using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Encaissements;
using Shwo.Application.Inscriptions;
using Shwo.Application.Tests.Fakes;
using Shwo.Application.Ventes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>La vente d'un livre depuis l'onglet Documents, à un apprenant ou à un client, sans inscription.</summary>
public class VentesComptoirTests
{
    private readonly FauxVenteComptoirDepot _ventes = new();
    private readonly FauxDocumentDepot _documents = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxCentreDepot _centres = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 22, 9, 30, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Apprenant _paul;
    private readonly Apprenant _rose;
    private readonly Document _menschen = Document.Creer("Menschen A1", null, null, Montant.Creer(15_000m));

    public VentesComptoirTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bastos);
        _paul = Apprenant.Creer("Ndongo", "Paul", Telephone.Creer("677001122"), null, LangueInterface.Francais, _akwa.Id);
        _apprenants.Ajouter(_paul);
        _rose = Apprenant.CreerClient("Éto", "Rose", Telephone.Creer("699887766"), _akwa.Id);
        _apprenants.Ajouter(_rose);
        _menschen.MettreEnStock(_akwa.Id, 10, _horloge.GetUtcNow());
        _documents.Ajouter(_menschen);
    }

    private Task<Resultat<VenteEnregistree>> VendreAsync(
        Guid? acheteurId = null, int quantite = 2, Guid? siteId = null, Guid? siteImpose = null) =>
        new VendreAuComptoir(
                _ventes, _documents, _apprenants, _sites, _uniteDeTravail, _horloge, new FauxPerimetre(siteImpose),
                _centres, new FauxCentreCourant(null), new FauxReferencePaiementDepot(new FauxInscriptionDepot(), _ventes),
                NullLogger<VendreAuComptoir>.Instance)
            .ExecuterAsync(new VendreAuComptoirCommande(
                siteId ?? _akwa.Id, _menschen.Id, acheteurId, quantite, ModePaiement.Especes, null));

    private ObtenirRecuVenteComptoir Recu(Guid? siteImpose = null) =>
        new(_ventes, _apprenants, _sites, new FauxPerimetre(siteImpose), _centres, new FauxCentreCourant(null));

    private Task<Resultat<RecuVenteDto>> AnnulerAsync(Guid venteId, Guid? siteImpose = null) =>
        new AnnulerVenteComptoir(
                _ventes, _documents, _uniteDeTravail, _horloge, new FauxPerimetre(siteImpose), Recu(siteImpose),
                NullLogger<AnnulerVenteComptoir>.Instance)
            .ExecuterAsync(new AnnulerVenteComptoirCommande(venteId, "Erreur de saisie"));

    private Task<Resultat<AcheteurDto>> EnregistrerAsync(string nom, string prenom, string telephone, Guid? siteImpose = null) =>
        new EnregistrerClient(_apprenants, _sites, _uniteDeTravail, new FauxPerimetre(siteImpose))
            .ExecuterAsync(new EnregistrerClientCommande(nom, prenom, telephone, _akwa.Id));

    private async Task<PageEncaissementsDto> EncaissementsAsync(Guid? apprenantId = null, Niveau? niveau = null) =>
        (await new ListerEncaissements(_apprenants, new FauxInscriptionDepot(), _ventes, FauxPerimetre.Tous)
            .ExecuterAsync(new ListerEncaissementsRequete(_akwa.Id, Niveau: niveau, ApprenantId: apprenantId))).Valeur!;

    [Fact]
    public async Task Un_livre_vendu_a_un_client_sort_du_stock_et_donne_un_recu_a_son_nom()
    {
        VenteEnregistree vente = (await VendreAsync( _rose.Id, siteImpose: _akwa.Id)).Valeur!;

        Assert.Equal((30_000m, 8), (vente.Montant, vente.StockRestant));
        Assert.Equal(8, _menschen.QuantiteEnStock(_akwa.Id));
        RecuVenteDto recu = (await Recu().ExecuterAsync(vente.VenteId)).Valeur!;
        Assert.Equal(("Rose Éto", "+237699887766", "Akwa", "Menschen A1", 2), (recu.Apprenant, recu.Telephone, recu.Site, recu.Document, recu.Quantite));
    }

    [Fact]
    public async Task Un_apprenant_achete_sans_avoir_d_inscription()
    {
        VenteEnregistree vente = (await VendreAsync( _paul.Id)).Valeur!;

        Assert.Equal("Paul Ndongo", (await Recu().ExecuterAsync(vente.VenteId)).Valeur!.Apprenant);
    }

    [Fact]
    public async Task Il_faut_un_acheteur_connu_et_pas_archive()
    {
        Assert.Equal("saisie-invalide", (await VendreAsync()).Erreur!.Code);
        Assert.Equal("introuvable", (await VendreAsync(Guid.NewGuid())).Erreur!.Code);
        _rose.Archiver(_horloge.GetUtcNow());
        Assert.Equal("introuvable", (await VendreAsync(_rose.Id)).Erreur!.Code);
        Assert.Empty(_ventes.Ventes);
    }

    [Fact]
    public async Task Sans_assez_d_exemplaires_rien_n_est_vendu()
    {
        Resultat<VenteEnregistree> resultat = await VendreAsync( _rose.Id, quantite: 11);

        Assert.Equal("Il ne reste que 10 exemplaires de « Menschen A1 » à Akwa.", resultat.Erreur!.Message);
        Assert.Equal((10, 0), (_menschen.QuantiteEnStock(_akwa.Id), _uniteDeTravail.NombreDeSauvegardes));
    }

    [Fact]
    public async Task La_secretaire_d_un_autre_site_ne_peut_ni_vendre_ni_lire_ni_annuler()
    {
        Assert.Equal("introuvable", (await VendreAsync( _rose.Id, siteImpose: _bastos.Id)).Erreur!.Code);
        // Dans son propre site, elle ne peut pas désigner un acheteur d'un autre.
        Assert.Equal("L'acheteur est introuvable.", (await VendreAsync( _rose.Id, siteId: _bastos.Id, siteImpose: _bastos.Id)).Erreur!.Message);

        VenteEnregistree vente = (await VendreAsync( _rose.Id)).Valeur!;
        Assert.Equal("introuvable", (await Recu(_bastos.Id).ExecuterAsync(vente.VenteId)).Erreur!.Code);
        Assert.Equal("introuvable", (await AnnulerAsync(vente.VenteId, _bastos.Id)).Erreur!.Code);
    }

    [Fact]
    public async Task Une_vente_annulee_rend_les_exemplaires_et_sort_des_encaissements()
    {
        VenteEnregistree vente = (await VendreAsync( _rose.Id)).Valeur!;

        RecuVenteDto recu = (await AnnulerAsync(vente.VenteId)).Valeur!;

        Assert.Equal((true, "Erreur de saisie"), (recu.EstAnnulee, recu.MotifAnnulation));
        Assert.Equal(10, _menschen.QuantiteEnStock(_akwa.Id));
        Assert.Empty((await EncaissementsAsync()).Lignes);
        await Assert.ThrowsAsync<InvalidOperationException>(() => AnnulerAsync(vente.VenteId));
    }

    [Fact]
    public async Task Les_encaissements_comptent_la_vente_sans_cours_ni_solde()
    {
        await VendreAsync( _rose.Id);
        await VendreAsync( _paul.Id, quantite: 1);

        PageEncaissementsDto page = await EncaissementsAsync();
        Assert.Equal(45_000m, page.MontantTotal);
        LigneEncaissementDto deRose = page.Lignes.Single(l => l.Prenom == "Rose");
        Assert.Equal((null, _rose.Id, null, null, "Menschen A1"), (deRose.InscriptionId, deRose.ApprenantId, deRose.LangueId, deRose.SoldeApres, deRose.Document));

        Assert.Equal("Paul", Assert.Single((await EncaissementsAsync(apprenantId: _paul.Id)).Lignes).Prenom);
        Assert.Empty((await EncaissementsAsync(niveau: Niveau.A1)).Lignes);
    }

    [Fact]
    public async Task La_liste_des_acheteurs_reunit_apprenants_et_clients_sans_souci_d_accent()
    {
        RechercherAcheteurs rechercher = new(_apprenants, new FauxPerimetre(_akwa.Id));

        IReadOnlyList<AcheteurDto> tous = await rechercher.ExecuterAsync(new RechercherAcheteursRequete(null, null));
        Assert.Equal([("Éto", TypeAcheteur.Client), ("Ndongo", TypeAcheteur.Apprenant)], tous.Select(a => (a.Nom, a.Type)));
        Assert.Equal(_rose.Id, Assert.Single(await rechercher.ExecuterAsync(new RechercherAcheteursRequete("rose eto", null))).Id);
        Assert.Equal(_paul.Id, Assert.Single(await rechercher.ExecuterAsync(new RechercherAcheteursRequete("677 00", null))).Id);
        Assert.Empty(await new RechercherAcheteurs(_apprenants, new FauxPerimetre(_bastos.Id))
            .ExecuterAsync(new RechercherAcheteursRequete(null, _akwa.Id)));
    }

    [Fact]
    public async Task Un_client_enregistre_a_une_fiche_marquee_client()
    {
        AcheteurDto client = (await EnregistrerAsync("Fouda", "Jean", "655 44 33 22", _akwa.Id)).Valeur!;

        Assert.Equal((TypeAcheteur.Client, "+237655443322"), (client.Type, client.Telephone));
        Apprenant fiche = _apprenants.Apprenants.Single(a => a.Id == client.Id);
        Assert.Equal((true, false), (fiche.EstClient, fiche.FicheComplete));
    }

    [Fact]
    public async Task La_meme_personne_ne_s_enregistre_pas_deux_fois_mais_un_numero_se_partage()
    {
        Assert.Equal("conflit", (await EnregistrerAsync("éto", "ROSE", "699887766")).Erreur!.Code);
        Assert.Equal("conflit", (await EnregistrerAsync("Ndongo", "Paul", "677001122")).Erreur!.Code);
        Assert.True((await EnregistrerAsync("Éto", "Marc", "699887766")).EstSucces);
        Assert.Equal("introuvable", (await EnregistrerAsync("Fouda", "Jean", "655443322", _bastos.Id)).Erreur!.Code);
    }

    [Fact]
    public async Task On_corrige_les_coordonnees_d_un_client_sans_sa_piece_mais_pas_celles_d_un_apprenant()
    {
        ModifierApprenant modifier = new(_apprenants, _uniteDeTravail, FauxPerimetre.Tous, new FausseUniciteEmail(), _horloge);
        ModifierApprenantCommande Correction(Guid id) => new(id, "Eto'o", "Rose", "699887700", null, LangueInterface.Francais, null);

        Assert.True((await modifier.ExecuterAsync(Correction(_rose.Id))).Valeur!.EstClient);
        Assert.Equal(("Eto'o", "+237699887700"), (_rose.Nom, _rose.Telephone.Valeur));
        Assert.Equal("saisie-invalide", (await modifier.ExecuterAsync(Correction(_paul.Id))).Erreur!.Code);
    }
}
