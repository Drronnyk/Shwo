using Shwo.Domain.Documents;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Documents;

public class DocumentTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();
    private static readonly Guid Allemand = Guid.NewGuid();
    private static readonly DateTimeOffset Lundi = new(2027, 3, 22, 9, 0, 0, TimeSpan.Zero);

    private static Document Manuel() =>
        Document.Creer("Menschen A1 – livre de l'élève", Allemand, Niveau.A1, Montant.Creer(15_000m));

    // ---------- Créer, modifier ----------

    [Fact]
    public void Un_nouveau_document_est_actif_et_sans_stock()
    {
        Document document = Manuel();

        Assert.Equal("Menschen A1 – livre de l'élève", document.Titre);
        Assert.Equal(Allemand, document.LangueId);
        Assert.Equal(Niveau.A1, document.Niveau);
        Assert.Equal(Montant.Creer(15_000m), document.Prix);
        Assert.True(document.Actif);
        Assert.Equal(0, document.QuantiteEnStock(Akwa));
        Assert.Empty(document.Mouvements);
    }

    [Fact]
    public void Un_document_general_n_a_ni_langue_ni_niveau()
    {
        Document dictionnaire = Document.Creer("  Dictionnaire bilingue  ", null, null, Montant.Creer(8_000m));

        Assert.Equal("Dictionnaire bilingue", dictionnaire.Titre);
        Assert.Null(dictionnaire.LangueId);
        Assert.Null(dictionnaire.Niveau);
    }

    [Fact]
    public void Un_niveau_sans_langue_est_refuse()
    {
        ArgumentException erreur = Assert.Throws<ArgumentException>(
            () => Document.Creer("Cahier", null, Niveau.B1, Montant.Creer(2_000m)));

        Assert.Contains("langue", erreur.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Le_titre_est_obligatoire(string titre)
    {
        Assert.Throws<ArgumentException>(() => Document.Creer(titre, null, null, Montant.Creer(2_000m)));
    }

    [Fact]
    public void Un_titre_trop_long_est_refuse()
    {
        Assert.Throws<ArgumentException>(
            () => Document.Creer(new string('a', Document.LongueurMaxTitre + 1), null, null, Montant.Creer(2_000m)));
    }

    [Fact]
    public void Un_document_gratuit_est_refuse()
    {
        ArgumentException erreur = Assert.Throws<ArgumentException>(
            () => Document.Creer("Cahier", null, null, Montant.Zero));

        Assert.Contains("prix", erreur.Message);
    }

    [Fact]
    public void Modifier_change_le_titre_le_rattachement_et_le_prix()
    {
        Document document = Manuel();

        document.Modifier("Menschen A1.1", null, null, Montant.Creer(12_500m));

        Assert.Equal("Menschen A1.1", document.Titre);
        Assert.Null(document.LangueId);
        Assert.Null(document.Niveau);
        Assert.Equal(Montant.Creer(12_500m), document.Prix);
    }

    [Fact]
    public void Une_modification_invalide_ne_change_rien()
    {
        Document document = Manuel();

        Assert.Throws<ArgumentException>(() => document.Modifier("Nouveau titre", null, Niveau.A2, Montant.Creer(1_000m)));

        Assert.Equal("Menschen A1 – livre de l'élève", document.Titre);
        Assert.Equal(Montant.Creer(15_000m), document.Prix);
    }

    // ---------- Retirer du catalogue ----------

    [Fact]
    public void On_retire_puis_remet_un_document_au_catalogue()
    {
        Document document = Manuel();

        document.Retirer();
        Assert.False(document.Actif);

        document.Remettre();
        Assert.True(document.Actif);
    }

    [Fact]
    public void Retirer_deux_fois_est_impossible()
    {
        Document document = Manuel();
        document.Retirer();

        Assert.Throws<InvalidOperationException>(document.Retirer);
    }

    [Fact]
    public void Remettre_un_document_deja_au_catalogue_est_impossible()
    {
        Assert.Throws<InvalidOperationException>(Manuel().Remettre);
    }

    // ---------- Mettre en stock ----------

    [Fact]
    public void Une_entree_en_stock_s_ajoute_au_stock_du_site_seulement()
    {
        Document document = Manuel();

        document.MettreEnStock(Akwa, 20, Lundi);
        document.MettreEnStock(Akwa, 5, Lundi.AddDays(1));
        document.MettreEnStock(Bastos, 3, Lundi);

        Assert.Equal(25, document.QuantiteEnStock(Akwa));
        Assert.Equal(3, document.QuantiteEnStock(Bastos));
        Assert.Equal(0, document.QuantiteEnStock(Guid.NewGuid()));
    }

    [Fact]
    public void Chaque_entree_est_gardee_dans_l_historique()
    {
        Document document = Manuel();

        MouvementStock mouvement = document.MettreEnStock(Akwa, 20, Lundi);

        Assert.Same(mouvement, Assert.Single(document.Mouvements));
        Assert.Equal(Akwa, mouvement.SiteId);
        Assert.Equal(TypeMouvementStock.Entree, mouvement.Type);
        Assert.Equal(20, mouvement.Quantite);
        Assert.Equal(Lundi, mouvement.Le);
        Assert.Equal(20, mouvement.StockApres);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(Document.QuantiteMaxParMouvement + 1)]
    public void Une_quantite_hors_limites_est_refusee(int quantite)
    {
        Document document = Manuel();

        Assert.Throws<ArgumentException>(() => document.MettreEnStock(Akwa, quantite, Lundi));
        Assert.Empty(document.Mouvements);
    }

    [Fact]
    public void Une_entree_sans_site_est_refusee()
    {
        Assert.Throws<ArgumentException>(() => Manuel().MettreEnStock(Guid.Empty, 5, Lundi));
    }

    [Fact]
    public void On_ne_met_pas_en_stock_un_document_retire_du_catalogue()
    {
        Document document = Manuel();
        document.Retirer();

        Assert.Throws<InvalidOperationException>(() => document.MettreEnStock(Akwa, 5, Lundi));
    }
}

public class DocumentVenteTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();
    private static readonly Guid Vente = Guid.NewGuid();
    private static readonly DateTimeOffset Lundi = new(2027, 3, 22, 9, 0, 0, TimeSpan.Zero);

    private static Document ManuelEnStock(int quantite = 10)
    {
        Document document = Document.Creer("Menschen A1", null, null, Montant.Creer(15_000m));
        document.MettreEnStock(Akwa, quantite, Lundi);
        return document;
    }

    [Fact]
    public void Une_vente_sort_les_exemplaires_du_stock_du_site_tout_de_suite()
    {
        Document document = ManuelEnStock(10);
        document.MettreEnStock(Bastos, 4, Lundi);

        MouvementStock mouvement = document.Destocker(Akwa, 3, Vente, Lundi.AddHours(1));

        Assert.Equal((7, 4), (document.QuantiteEnStock(Akwa), document.QuantiteEnStock(Bastos)));
        Assert.Equal((TypeMouvementStock.Vente, 3, 7, (Guid?)Vente), (mouvement.Type, mouvement.Quantite, mouvement.StockApres, mouvement.VenteId));
    }

    [Fact]
    public void On_ne_vend_pas_plus_que_le_stock_du_site()
    {
        Document document = ManuelEnStock(2);
        document.MettreEnStock(Bastos, 50, Lundi);

        InvalidOperationException erreur = Assert.Throws<InvalidOperationException>(() => document.Destocker(Akwa, 3, Vente, Lundi));

        Assert.Contains("2 exemplaires", erreur.Message);
        Assert.Equal(2, document.QuantiteEnStock(Akwa));
    }

    [Fact]
    public void Un_site_sans_stock_ne_vend_rien()
    {
        InvalidOperationException erreur = Assert.Throws<InvalidOperationException>(
            () => ManuelEnStock().Destocker(Bastos, 1, Vente, Lundi));

        Assert.Contains("plus aucun exemplaire", erreur.Message);
    }

    [Fact]
    public void On_ne_vend_pas_un_document_retire_du_catalogue()
    {
        Document document = ManuelEnStock();
        document.Retirer();

        Assert.Throws<InvalidOperationException>(() => document.Destocker(Akwa, 1, Vente, Lundi));
    }

    [Fact]
    public void Une_vente_annulee_remet_les_exemplaires_en_stock_meme_si_le_document_est_retire()
    {
        Document document = ManuelEnStock(10);
        document.Destocker(Akwa, 3, Vente, Lundi);
        document.Retirer();

        MouvementStock retour = document.RemettreEnStock(Akwa, 3, Vente, Lundi.AddDays(1));

        Assert.Equal(10, document.QuantiteEnStock(Akwa));
        Assert.Equal((TypeMouvementStock.RetourVente, 3, 10, (Guid?)Vente), (retour.Type, retour.Quantite, retour.StockApres, retour.VenteId));
    }

    [Fact]
    public void Une_mise_en_stock_ordinaire_n_est_liee_a_aucune_vente()
    {
        Assert.Null(Assert.Single(ManuelEnStock().Mouvements).VenteId);
    }
}
