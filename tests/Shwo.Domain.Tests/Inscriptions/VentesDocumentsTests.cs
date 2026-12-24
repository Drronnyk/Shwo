using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Inscriptions;

/// <summary>Un manuel vendu à l'apprenant d'une inscription, payé comptant : il ne s'ajoute pas à ce qu'il doit.</summary>
public class VentesDocumentsTests
{
    private static readonly Guid SiteId = Guid.NewGuid();
    private static readonly Guid ManuelId = Guid.NewGuid();
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    private static Inscription Inscription() =>
        Domain.Inscriptions.Inscription.Creer(
            Guid.NewGuid(), SiteId, Tarif.Creer(Guid.NewGuid(), SiteId, Niveau.A1, Montant.Creer(75_000m)), Montant.Creer(10_000m), Le20Mars, 12);

    private static VenteDocument Vendre(Inscription inscription, int quantite = 1, ModePaiement mode = ModePaiement.Especes, string? reference = null) =>
        inscription.VendreDocument(ManuelId, "Menschen A1", Montant.Creer(15_000m), quantite, mode, reference, Le20Mars);

    [Fact]
    public void Une_vente_copie_le_titre_et_le_prix_du_document()
    {
        Inscription inscription = Inscription();

        VenteDocument vente = Vendre(inscription, quantite: 2);

        Assert.Same(vente, Assert.Single(inscription.Ventes));
        Assert.Equal((ManuelId, "Menschen A1", 2), (vente.DocumentId, vente.Titre, vente.Quantite));
        Assert.Equal(Montant.Creer(15_000m), vente.PrixUnitaire);
        Assert.Equal(Montant.Creer(30_000m), vente.Montant);
        Assert.Equal((ModePaiement.Especes, (string?)null, Le20Mars), (vente.Mode, vente.Reference, vente.DateVente));
        Assert.False(vente.EstAnnulee);
        Assert.Equal(0, vente.NumeroRecu);
    }

    [Fact]
    public void Une_vente_payee_comptant_ne_change_pas_ce_que_doit_l_apprenant()
    {
        Inscription inscription = Inscription();
        Montant du = inscription.TotalDu;

        Vendre(inscription);

        Assert.Equal(du, inscription.TotalDu);
        Assert.Equal(Montant.Zero, inscription.TotalPaye);
        Assert.Equal(du, inscription.ResteAPayer);
    }

    [Fact]
    public void Le_mobile_money_exige_sa_reference()
    {
        Inscription inscription = Inscription();

        Assert.Throws<ArgumentException>(() => Vendre(inscription, mode: ModePaiement.OrangeMoney));

        VenteDocument vente = Vendre(inscription, mode: ModePaiement.OrangeMoney, reference: "  OM-123 ");
        Assert.Equal("OM-123", vente.Reference);
    }

    [Fact]
    public void Les_especes_n_ont_pas_de_reference()
    {
        VenteDocument vente = Vendre(Inscription(), reference: "inutile");

        Assert.Null(vente.Reference);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(VenteDocument.QuantiteMax + 1)]
    public void Une_quantite_hors_limites_est_refusee(int quantite)
    {
        Inscription inscription = Inscription();

        Assert.Throws<ArgumentException>(() => Vendre(inscription, quantite));
        Assert.Empty(inscription.Ventes);
    }

    [Fact]
    public void Un_titre_vide_ou_un_document_inconnu_est_refuse()
    {
        Inscription inscription = Inscription();

        Assert.Throws<ArgumentException>(() => inscription.VendreDocument(
            ManuelId, " ", Montant.Creer(15_000m), 1, ModePaiement.Especes, null, Le20Mars));
        Assert.Throws<ArgumentException>(() => inscription.VendreDocument(
            Guid.Empty, "Menschen A1", Montant.Creer(15_000m), 1, ModePaiement.Especes, null, Le20Mars));
    }

    [Fact]
    public void On_ne_vend_pas_sur_une_inscription_terminee()
    {
        Inscription inscription = Inscription();
        inscription.Terminer(Le20Mars.AddDays(10));

        Assert.Throws<InvalidOperationException>(() => Vendre(inscription));
    }

    [Fact]
    public void Une_vente_s_annule_avec_un_motif_et_reste_dans_l_historique()
    {
        Inscription inscription = Inscription();
        VenteDocument vente = Vendre(inscription);

        VenteDocument annulee = inscription.AnnulerVente(vente.Id, "  Manuel déjà acheté ailleurs ");

        Assert.Same(vente, annulee);
        Assert.True(vente.EstAnnulee);
        Assert.Equal("Manuel déjà acheté ailleurs", vente.MotifAnnulation);
        Assert.Single(inscription.Ventes);
    }

    [Fact]
    public void Une_annulation_exige_un_motif()
    {
        Inscription inscription = Inscription();
        VenteDocument vente = Vendre(inscription);

        Assert.Throws<ArgumentException>(() => inscription.AnnulerVente(vente.Id, ""));
        Assert.False(vente.EstAnnulee);
    }

    [Fact]
    public void Une_vente_ne_s_annule_qu_une_fois()
    {
        Inscription inscription = Inscription();
        VenteDocument vente = Vendre(inscription);
        inscription.AnnulerVente(vente.Id, "Erreur de saisie");

        Assert.Throws<InvalidOperationException>(() => inscription.AnnulerVente(vente.Id, "Encore"));
    }

    [Fact]
    public void Annuler_la_vente_d_une_autre_inscription_est_impossible()
    {
        Assert.Throws<InvalidOperationException>(() => Inscription().AnnulerVente(Guid.NewGuid(), "Erreur"));
    }

    [Fact]
    public void Un_manuel_regle_avec_le_cours_rejoint_sa_facture_tant_qu_aucun_n_est_annule()
    {
        Inscription inscription = Inscription();
        Paiement paiement = inscription.EnregistrerPaiement(Montant.Creer(10_000m), ModePaiement.Especes, null, Le20Mars);
        VenteDocument vente = VendreAvec(inscription, paiement, ModePaiement.Especes, null, Le20Mars);

        Assert.Same(vente, Assert.Single(inscription.VentesRegleesAvec(paiement)));

        inscription.AnnulerPaiement(paiement.Id, "Erreur");
        Assert.Empty(inscription.VentesRegleesAvec(paiement));
    }

    [Fact]
    public void Une_vente_reglee_autrement_que_le_cours_garde_son_propre_recu()
    {
        Inscription inscription = Inscription();
        Paiement paiement = inscription.EnregistrerPaiement(Montant.Creer(10_000m), ModePaiement.OrangeMoney, "OM-1", Le20Mars);

        VendreAvec(inscription, paiement, ModePaiement.Especes, null, Le20Mars);
        VendreAvec(inscription, paiement, ModePaiement.OrangeMoney, "OM-2", Le20Mars);
        VendreAvec(inscription, paiement, ModePaiement.OrangeMoney, "OM-1", Le20Mars.AddDays(1));

        Assert.All(inscription.Ventes, v => Assert.Null(v.PaiementId));
        Assert.Empty(inscription.VentesRegleesAvec(paiement));
    }

    [Fact]
    public void Une_vente_ne_rejoint_pas_le_paiement_d_une_autre_inscription()
    {
        Paiement ailleurs = Inscription().EnregistrerPaiement(Montant.Creer(10_000m), ModePaiement.Especes, null, Le20Mars);

        Assert.Throws<InvalidOperationException>(() => VendreAvec(Inscription(), ailleurs, ModePaiement.Especes, null, Le20Mars));
    }

    private static VenteDocument VendreAvec(Inscription inscription, Paiement paiement, ModePaiement mode, string? reference, DateOnly date) =>
        inscription.VendreDocument(ManuelId, "Menschen A1", Montant.Creer(15_000m), 1, mode, reference, date, paiement.Id);
}
