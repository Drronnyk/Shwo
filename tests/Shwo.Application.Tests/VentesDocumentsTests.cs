using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Inscriptions;
using Shwo.Application.Recus;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Centres;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// La vente comptant d'un manuel à l'apprenant d'une inscription : un reçu à part, et les exemplaires
/// sortent tout de suite du stock du site de l'inscription. Une vente annulée les y remet.
/// </summary>
public class VentesDocumentsTests
{
    private readonly FauxInscriptionDepot _inscriptions = new();
    private readonly FauxDocumentDepot _documents = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxCentreDepot _centres = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 22, 9, 30, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Langue _allemand = Langue.Creer("Allemand", "de");
    private readonly Apprenant _paul;
    private readonly Inscription _inscription;
    private readonly Document _menschen;

    public VentesDocumentsTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bastos);
        _langues.Ajouter(_allemand);
        _paul = Apprenant.Creer("Ndongo", "Paul", Telephone.Creer("677001122"), null, LangueInterface.Francais, _akwa.Id);
        _apprenants.Ajouter(_paul);

        Tarif tarif = Tarif.Creer(_allemand.Id, _akwa.Id, Niveau.A1, Montant.Creer(60_000m));
        _inscription = Inscription.Creer(_paul.Id, _akwa.Id, tarif, Montant.Creer(10_000m), new DateOnly(2027, 3, 22), 12);
        _inscriptions.Ajouter(_inscription);

        _menschen = Document.Creer("Menschen A1", _allemand.Id, Niveau.A1, Montant.Creer(15_000m));
        _menschen.MettreEnStock(_akwa.Id, 10, _horloge.GetUtcNow());
        _menschen.MettreEnStock(_bastos.Id, 50, _horloge.GetUtcNow());
        _documents.Ajouter(_menschen);
    }

    private VendreDocument Vendre(Guid? siteImpose = null, Guid? centreId = null) => new(
        _inscriptions, _documents, _sites, _uniteDeTravail, _horloge, new FauxPerimetre(siteImpose),
        _centres, new FauxCentreCourant(centreId), new FauxReferencePaiementDepot(_inscriptions), NullLogger<VendreDocument>.Instance);

    private AnnulerVenteDocument Annuler(Guid? siteImpose = null) => new(
        _inscriptions, _documents, _uniteDeTravail, _horloge, new FauxPerimetre(siteImpose), NullLogger<AnnulerVenteDocument>.Instance);

    private ObtenirRecuVente Recu() => new(
        _inscriptions, _apprenants, _sites, FauxPerimetre.Tous, _centres, new FauxCentreCourant(null));

    private Task<Resultat<VenteEnregistree>> VendreAsync(int quantite = 2, ModePaiement mode = ModePaiement.Especes, string? reference = null) =>
        Vendre(_akwa.Id).ExecuterAsync(new VendreDocumentCommande(_inscription.Id, _menschen.Id, quantite, mode, reference));

    [Fact]
    public async Task Le_recu_d_une_vente_s_imprime_avec_le_document_et_sans_solde()
    {
        VenteEnregistree vente = (await VendreAsync(2, ModePaiement.VirementBancaire, "VIR-1")).Valeur!;
        FauxGenerateurRecu generateur = new();

        ObtenirRecu obtenirPaiement = new(
            _inscriptions, _apprenants, _sites, _langues, FauxPerimetre.Tous, _centres, new FauxCentreCourant(null));
        await new ImprimerRecuVente(
                Recu(), new ImprimerRecu(obtenirPaiement, _centres, new FauxCentreCourant(null), generateur), _centres, new FauxCentreCourant(null), generateur)
            .ExecuterAsync(_inscription.Id, vente.VenteId, FormatRecu.Pdf);

        Assert.Equal("Menschen A1, 2 × 15 000 FCFA", generateur.Recu!.Lignes[1].Valeur.Replace('\u00a0', ' '));
        Assert.Equal("Virement bancaire, référence VIR-1", generateur.Recu.Lignes[2].Valeur);
        Assert.Null(generateur.Recu.Solde);
    }

    // ---------- Vendre ----------

    [Fact]
    public async Task Une_vente_par_un_moyen_desactive_est_refusee_et_ne_touche_pas_au_stock()
    {
        Centre centre = Centre.Creer("BingDeutsch", _horloge.GetUtcNow());
        centre.ChoisirModesPaiement([ModePaiement.Especes]);
        _centres.Centres.Add(centre);

        Resultat<VenteEnregistree> resultat = await Vendre(_akwa.Id, centre.Id).ExecuterAsync(
            new VendreDocumentCommande(_inscription.Id, _menschen.Id, 1, ModePaiement.VirementBancaire, "VIR-1"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal(10, _menschen.QuantiteEnStock(_akwa.Id));
        Assert.Empty(_inscription.Ventes);
    }

    [Fact]
    public async Task La_secretaire_vend_deux_manuels_et_le_stock_du_site_baisse_aussitot()
    {
        Resultat<VenteEnregistree> resultat = await VendreAsync(2, ModePaiement.OrangeMoney, "OM-42");

        VenteEnregistree vente = resultat.Valeur!;
        Assert.Equal(30_000m, vente.Montant);
        Assert.Equal(8, vente.StockRestant);
        Assert.Equal(8, _menschen.QuantiteEnStock(_akwa.Id));
        Assert.Equal(50, _menschen.QuantiteEnStock(_bastos.Id)); // le stock des autres sites ne bouge pas

        VenteDocument enregistree = Assert.Single(_inscription.Ventes);
        Assert.Equal(("Menschen A1", 2, Montant.Creer(15_000m), "OM-42", new DateOnly(2027, 3, 22)),
            (enregistree.Titre, enregistree.Quantite, enregistree.PrixUnitaire, enregistree.Reference, enregistree.DateVente));
        Assert.Equal(enregistree.Id, vente.VenteId);

        MouvementStock sortie = Assert.Single(_menschen.Mouvements, m => m.Type == TypeMouvementStock.Vente);
        Assert.Equal((_akwa.Id, 2, (Guid?)enregistree.Id), (sortie.SiteId, sortie.Quantite, sortie.VenteId));
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_vente_ne_se_rattache_pas_au_paiement_d_un_autre()
    {
        Resultat<VenteEnregistree> resultat = await Vendre().ExecuterAsync(
            new VendreDocumentCommande(_inscription.Id, _menschen.Id, 1, ModePaiement.Especes, null, Guid.NewGuid()));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal(10, _menschen.QuantiteEnStock(_akwa.Id));
    }

    [Fact]
    public async Task La_vente_ne_change_pas_ce_que_l_apprenant_doit_pour_ses_cours()
    {
        decimal resteAvant = _inscription.ResteAPayer.Valeur;

        await VendreAsync();

        Assert.Equal(resteAvant, _inscription.ResteAPayer.Valeur);
    }

    [Fact]
    public async Task Sans_assez_d_exemplaires_dans_le_site_la_vente_est_refusee_et_rien_ne_bouge()
    {
        Resultat<VenteEnregistree> resultat = await VendreAsync(12);

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("Il ne reste que 10 exemplaires de « Menschen A1 » à Akwa", resultat.Erreur.Message);
        Assert.Empty(_inscription.Ventes);
        Assert.Equal(10, _menschen.QuantiteEnStock(_akwa.Id));
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_document_absent_du_site_est_signale_comme_epuise()
    {
        Document cahier = Document.Creer("Cahier d'exercices", null, null, Montant.Creer(2_000m));
        _documents.Ajouter(cahier);

        Resultat<VenteEnregistree> resultat = await Vendre().ExecuterAsync(
            new VendreDocumentCommande(_inscription.Id, cahier.Id, 1, ModePaiement.Especes, null));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("Il n'y a plus aucun exemplaire de « Cahier d'exercices » à Akwa", resultat.Erreur.Message);
    }

    [Fact]
    public async Task Un_document_retire_du_catalogue_ne_se_vend_plus()
    {
        _menschen.Retirer();

        Resultat<VenteEnregistree> resultat = await VendreAsync();

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("retiré du catalogue", resultat.Erreur.Message);
        Assert.Empty(_inscription.Ventes);
    }

    [Fact]
    public async Task Une_inscription_terminee_ne_recoit_plus_de_vente()
    {
        _inscription.Terminer(new DateOnly(2027, 3, 22));

        Resultat<VenteEnregistree> resultat = await VendreAsync();

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal(10, _menschen.QuantiteEnStock(_akwa.Id));
    }

    [Fact]
    public async Task Un_site_ferme_ne_vend_plus()
    {
        _akwa.Fermer();

        Resultat<VenteEnregistree> resultat = await VendreAsync();

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Contains("fermé", resultat.Erreur.Message);
    }

    [Fact]
    public async Task La_secretaire_d_un_autre_site_ne_voit_pas_l_inscription()
    {
        Resultat<VenteEnregistree> resultat = await Vendre(_bastos.Id).ExecuterAsync(
            new VendreDocumentCommande(_inscription.Id, _menschen.Id, 1, ModePaiement.Especes, null));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal(50, _menschen.QuantiteEnStock(_bastos.Id));
    }

    [Fact]
    public async Task Un_document_inconnu_est_introuvable()
    {
        Resultat<VenteEnregistree> resultat = await Vendre().ExecuterAsync(
            new VendreDocumentCommande(_inscription.Id, Guid.NewGuid(), 1, ModePaiement.Especes, null));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    // ---------- Annuler ----------

    [Fact]
    public async Task Annuler_une_vente_remet_les_exemplaires_en_stock_et_garde_la_trace()
    {
        Guid venteId = (await VendreAsync(3)).Valeur!.VenteId;

        Resultat<InscriptionDto> resultat = await Annuler(_akwa.Id).ExecuterAsync(
            new AnnulerVenteDocumentCommande(_inscription.Id, venteId, "Erreur de saisie"));

        VenteDocumentDto annulee = Assert.Single(resultat.Valeur!.Ventes);
        Assert.True(annulee.EstAnnulee);
        Assert.Equal("Erreur de saisie", annulee.MotifAnnulation);
        Assert.Equal(10, _menschen.QuantiteEnStock(_akwa.Id));

        MouvementStock retour = Assert.Single(_menschen.Mouvements, m => m.Type == TypeMouvementStock.RetourVente);
        Assert.Equal((_akwa.Id, 3, 10, (Guid?)venteId), (retour.SiteId, retour.Quantite, retour.StockApres, retour.VenteId));
    }

    [Fact]
    public async Task Une_vente_inconnue_est_introuvable()
    {
        Resultat<InscriptionDto> resultat = await Annuler().ExecuterAsync(
            new AnnulerVenteDocumentCommande(_inscription.Id, Guid.NewGuid(), "Erreur"));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task La_secretaire_d_un_autre_site_ne_peut_pas_annuler()
    {
        Guid venteId = (await VendreAsync()).Valeur!.VenteId;

        Resultat<InscriptionDto> resultat = await Annuler(_bastos.Id).ExecuterAsync(
            new AnnulerVenteDocumentCommande(_inscription.Id, venteId, "Erreur"));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.False(_inscription.Ventes[0].EstAnnulee);
    }

    // ---------- Fiche et reçu ----------

    [Fact]
    public async Task La_fiche_de_l_inscription_liste_les_ventes()
    {
        await VendreAsync(2, ModePaiement.OrangeMoney, "OM-42");

        VenteDocumentDto vente = Assert.Single(InscriptionDto.Depuis(_inscription, new DateOnly(2027, 3, 22)).Ventes);

        Assert.Equal((_menschen.Id, "Menschen A1", 2, 15_000m, 30_000m, ModePaiement.OrangeMoney, "OM-42"),
            (vente.DocumentId, vente.Titre, vente.Quantite, vente.PrixUnitaire, vente.Montant, vente.Mode, vente.Reference));
    }

    [Fact]
    public async Task Le_recu_d_une_vente_reprend_l_apprenant_le_site_et_le_document()
    {
        Guid venteId = (await VendreAsync(2)).Valeur!.VenteId;

        RecuVenteDto recu = (await Recu().ExecuterAsync(_inscription.Id, venteId)).Valeur!;

        Assert.Equal("REC-000000", recu.Numero); // le faux dépôt n'attribue pas de numéro
        Assert.Equal(("Paul Ndongo", "+237677001122", "Akwa"), (recu.Apprenant, recu.Telephone, recu.Site));
        Assert.Equal(("Menschen A1", 2, 15_000m, 30_000m, ModePaiement.Especes), (recu.Document, recu.Quantite, recu.PrixUnitaire, recu.Montant, recu.Mode));
        Assert.False(recu.EstAnnulee);
    }

    [Fact]
    public async Task Le_recu_d_une_vente_inconnue_est_introuvable()
    {
        Resultat<RecuVenteDto> resultat = await Recu().ExecuterAsync(_inscription.Id, Guid.NewGuid());

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
