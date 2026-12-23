using Microsoft.Extensions.Time.Testing;
using Shwo.Application.Common;
using Shwo.Application.Documents;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Documents;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>
/// L'onglet Documents : le directeur tient le catalogue (titre, prix, langue et niveau facultatifs),
/// chaque site met en stock les exemplaires qu'il reçoit.
/// </summary>
public class DocumentsTests
{
    private readonly FauxDocumentDepot _documents = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly FakeTimeProvider _horloge = new(new DateTimeOffset(2027, 3, 22, 9, 30, 0, TimeSpan.Zero));

    private readonly Site _akwa = Site.Creer("Akwa", "Douala");
    private readonly Site _bastos = Site.Creer("Bastos", "Yaoundé");
    private readonly Langue _allemand = Langue.Creer("Allemand", "de");

    public DocumentsTests()
    {
        _sites.Ajouter(_akwa);
        _sites.Ajouter(_bastos);
        _langues.Ajouter(_allemand);
    }

    private CreerDocument Creer() => new(_documents, _langues, _uniteDeTravail);

    private ModifierDocument Modifier() => new(_documents, _langues, _uniteDeTravail);

    private ChangerCatalogueDocument ChangerCatalogue() => new(_documents, _uniteDeTravail);

    private ListerDocuments Lister(Guid? siteImpose = null) => new(_documents, new FauxPerimetre(siteImpose));

    private MettreDocumentEnStock MettreEnStock(Guid? siteImpose = null) =>
        new(_documents, _sites, _uniteDeTravail, new FauxPerimetre(siteImpose), _horloge);

    private ListerMouvementsStock Mouvements(Guid? siteImpose = null) => new(_documents, new FauxPerimetre(siteImpose));

    private Document Ajouter(string titre = "Menschen A1", bool actif = true)
    {
        Document document = Document.Creer(titre, _allemand.Id, Niveau.A1, Montant.Creer(15_000m));
        if (!actif)
        {
            document.Retirer();
        }

        _documents.Ajouter(document);
        return document;
    }

    // ---------- Créer ----------

    [Fact]
    public async Task Le_directeur_cree_un_manuel_d_allemand_A1()
    {
        Resultat<DocumentDto> resultat = await Creer().ExecuterAsync(
            new CreerDocumentCommande("Menschen A1", _allemand.Id, Niveau.A1, 15_000m));

        DocumentDto dto = resultat.Valeur!;
        Assert.Equal("Menschen A1", dto.Titre);
        Assert.Equal(_allemand.Id, dto.LangueId);
        Assert.Equal(Niveau.A1, dto.Niveau);
        Assert.Equal(15_000m, dto.Prix);
        Assert.True(dto.Actif);
        Assert.Empty(dto.Stocks);
        Assert.Single(_documents.Documents);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Une_langue_inconnue_est_refusee()
    {
        Resultat<DocumentDto> resultat = await Creer().ExecuterAsync(
            new CreerDocumentCommande("Menschen A1", Guid.NewGuid(), Niveau.A1, 15_000m));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Empty(_documents.Documents);
    }

    [Fact]
    public async Task Deux_documents_ne_portent_pas_le_meme_titre()
    {
        Ajouter("Menschen A1");

        Resultat<DocumentDto> resultat = await Creer().ExecuterAsync(
            new CreerDocumentCommande("  menschen a1 ", null, null, 9_000m));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Single(_documents.Documents);
    }

    // ---------- Modifier ----------

    [Fact]
    public async Task Le_directeur_corrige_le_prix_d_un_document()
    {
        Document document = Ajouter();

        Resultat<DocumentDto> resultat = await Modifier().ExecuterAsync(
            new ModifierDocumentCommande(document.Id, "Menschen A1", _allemand.Id, Niveau.A1, 16_500m));

        Assert.Equal(16_500m, resultat.Valeur!.Prix);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Garder_son_propre_titre_n_est_pas_un_doublon()
    {
        Document document = Ajouter("Menschen A1");

        Resultat<DocumentDto> resultat = await Modifier().ExecuterAsync(
            new ModifierDocumentCommande(document.Id, "Menschen A1", null, null, 15_000m));

        Assert.True(resultat.EstSucces);
    }

    [Fact]
    public async Task Prendre_le_titre_d_un_autre_document_est_refuse()
    {
        Ajouter("Menschen A1");
        Document autre = Ajouter("Menschen A2");

        Resultat<DocumentDto> resultat = await Modifier().ExecuterAsync(
            new ModifierDocumentCommande(autre.Id, "Menschen A1", null, null, 15_000m));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal("Menschen A2", autre.Titre);
    }

    [Fact]
    public async Task Modifier_un_document_inconnu_echoue()
    {
        Resultat<DocumentDto> resultat = await Modifier().ExecuterAsync(
            new ModifierDocumentCommande(Guid.NewGuid(), "Menschen A1", null, null, 15_000m));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    // ---------- Retirer du catalogue ----------

    [Fact]
    public async Task On_retire_puis_remet_un_document_au_catalogue()
    {
        Document document = Ajouter();

        Assert.False((await ChangerCatalogue().ExecuterAsync(document.Id, actif: false)).Valeur!.Actif);
        Assert.True((await ChangerCatalogue().ExecuterAsync(document.Id, actif: true)).Valeur!.Actif);
        Assert.Equal(2, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Retirer_un_document_deja_retire_est_un_conflit()
    {
        Document document = Ajouter(actif: false);

        Resultat<DocumentDto> resultat = await ChangerCatalogue().ExecuterAsync(document.Id, actif: false);

        Assert.Equal("conflit", resultat.Erreur!.Code);
    }

    // ---------- Mettre en stock ----------

    [Fact]
    public async Task La_secretaire_met_en_stock_les_manuels_recus_a_akwa()
    {
        Document document = Ajouter();

        Resultat<DocumentDto> resultat = await MettreEnStock(_akwa.Id).ExecuterAsync(
            new MettreDocumentEnStockCommande(document.Id, _akwa.Id, 20));

        StockSiteDto stock = Assert.Single(resultat.Valeur!.Stocks);
        Assert.Equal(_akwa.Id, stock.SiteId);
        Assert.Equal(20, stock.Quantite);
        Assert.Equal(_horloge.GetUtcNow(), Assert.Single(document.Mouvements).Le);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task La_secretaire_ne_met_pas_en_stock_dans_un_autre_site()
    {
        Document document = Ajouter();

        Resultat<DocumentDto> resultat = await MettreEnStock(_akwa.Id).ExecuterAsync(
            new MettreDocumentEnStockCommande(document.Id, _bastos.Id, 20));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Equal(0, document.QuantiteEnStock(_bastos.Id));
    }

    [Fact]
    public async Task Le_directeur_met_en_stock_dans_n_importe_quel_site()
    {
        Document document = Ajouter();

        await MettreEnStock().ExecuterAsync(new MettreDocumentEnStockCommande(document.Id, _bastos.Id, 7));

        Assert.Equal(7, document.QuantiteEnStock(_bastos.Id));
    }

    [Fact]
    public async Task Un_site_ferme_ne_recoit_plus_de_stock()
    {
        Document document = Ajouter();
        _bastos.Fermer();

        Resultat<DocumentDto> resultat = await MettreEnStock().ExecuterAsync(
            new MettreDocumentEnStockCommande(document.Id, _bastos.Id, 7));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal(0, document.QuantiteEnStock(_bastos.Id));
    }

    [Fact]
    public async Task Un_document_retire_du_catalogue_ne_se_met_pas_en_stock()
    {
        Document document = Ajouter(actif: false);

        Resultat<DocumentDto> resultat = await MettreEnStock().ExecuterAsync(
            new MettreDocumentEnStockCommande(document.Id, _akwa.Id, 7));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_site_inconnu_est_refuse()
    {
        Document document = Ajouter();

        Resultat<DocumentDto> resultat = await MettreEnStock().ExecuterAsync(
            new MettreDocumentEnStockCommande(document.Id, Guid.NewGuid(), 7));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    // ---------- Lister ----------

    [Fact]
    public async Task Le_catalogue_montre_d_abord_les_documents_en_vente_par_ordre_alphabetique()
    {
        Ajouter("Netzwerk B1", actif: false);
        Ajouter("Menschen A2");
        Ajouter("Dictionnaire");

        IReadOnlyList<DocumentDto> liste = await Lister().ExecuterAsync();

        Assert.Equal(["Dictionnaire", "Menschen A2", "Netzwerk B1"], liste.Select(d => d.Titre));
    }

    [Fact]
    public async Task La_secretaire_ne_voit_que_le_stock_de_son_site()
    {
        Document document = Ajouter();
        document.MettreEnStock(_akwa.Id, 20, _horloge.GetUtcNow());
        document.MettreEnStock(_bastos.Id, 4, _horloge.GetUtcNow());

        DocumentDto vu = Assert.Single(await Lister(_akwa.Id).ExecuterAsync());

        StockSiteDto stock = Assert.Single(vu.Stocks);
        Assert.Equal(_akwa.Id, stock.SiteId);
        Assert.Equal(2, Assert.Single(await Lister().ExecuterAsync()).Stocks.Count);
    }

    // ---------- Historique ----------

    [Fact]
    public async Task L_historique_d_un_site_va_du_plus_recent_au_plus_ancien()
    {
        Document document = Ajouter();
        DateTimeOffset lundi = _horloge.GetUtcNow();
        document.MettreEnStock(_akwa.Id, 20, lundi);
        document.MettreEnStock(_bastos.Id, 4, lundi.AddHours(1));
        document.MettreEnStock(_akwa.Id, 5, lundi.AddDays(1));

        Resultat<IReadOnlyList<MouvementStockDto>> resultat = await Mouvements().ExecuterAsync(document.Id, _akwa.Id);

        Assert.Equal([5, 20], resultat.Valeur!.Select(m => m.Quantite));
        Assert.Equal([25, 20], resultat.Valeur!.Select(m => m.StockApres));
    }

    [Fact]
    public async Task La_secretaire_ne_lit_que_l_historique_de_son_site()
    {
        Document document = Ajouter();
        document.MettreEnStock(_akwa.Id, 20, _horloge.GetUtcNow());
        document.MettreEnStock(_bastos.Id, 4, _horloge.GetUtcNow());

        Resultat<IReadOnlyList<MouvementStockDto>> autreSite = await Mouvements(_akwa.Id).ExecuterAsync(document.Id, _bastos.Id);
        Resultat<IReadOnlyList<MouvementStockDto>> sansSite = await Mouvements(_akwa.Id).ExecuterAsync(document.Id, null);

        Assert.Equal("introuvable", autreSite.Erreur!.Code);
        Assert.Equal(_akwa.Id, Assert.Single(sansSite.Valeur!).SiteId);
    }

    [Fact]
    public async Task L_historique_d_un_document_inconnu_echoue()
    {
        Resultat<IReadOnlyList<MouvementStockDto>> resultat = await Mouvements().ExecuterAsync(Guid.NewGuid(), null);

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
