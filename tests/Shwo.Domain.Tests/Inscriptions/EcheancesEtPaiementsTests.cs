using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Inscriptions;

public class EcheancesEtPaiementsTests
{
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    private static Montant Fcfa(decimal valeur) => Montant.Creer(valeur);

    /// <summary>Anglais B1 : 75 000 FCFA le niveau, en 12 semaines ; frais d'inscription 10 000 FCFA.</summary>
    private static Inscription Inscrire(DateOnly dateDebut, decimal frais = 10_000m)
    {
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Fcfa(75_000m));
        return Inscription.Creer(Guid.NewGuid(), Guid.NewGuid(), tarif, Fcfa(frais), dateDebut, dureeSemaines: 12);
    }

    // ---------- Échéances ----------

    [Fact]
    public void A_l_inscription_les_frais_sont_dus_le_premier_jour_et_le_prix_du_niveau_a_sa_fin()
    {
        Inscription inscription = Inscrire(Le20Mars);

        Assert.Collection(
            inscription.Echeances,
            frais =>
            {
                Assert.Equal(TypeEcheance.FraisInscription, frais.Type);
                Assert.Equal(Fcfa(10_000m), frais.MontantDu);
                Assert.Equal(Le20Mars, frais.DateEcheance);
            },
            niveau =>
            {
                Assert.Equal(TypeEcheance.PrixNiveau, niveau.Type);
                Assert.Equal(Fcfa(75_000m), niveau.MontantDu);
                Assert.Equal(new DateOnly(2027, 6, 12), niveau.DateEcheance);
            });
        Assert.Equal(Fcfa(85_000m), inscription.TotalDu);
        Assert.Equal(new DateOnly(2027, 6, 12), inscription.DateFinNiveau);
    }

    [Fact]
    public void Sans_frais_d_inscription_seul_le_prix_du_niveau_est_du()
    {
        Inscription inscription = Inscrire(Le20Mars, frais: 0m);

        Echeance seule = Assert.Single(inscription.Echeances);
        Assert.Equal(TypeEcheance.PrixNiveau, seule.Type);
    }

    [Fact]
    public void Une_duree_de_niveau_impossible_est_refusee()
    {
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Fcfa(75_000m));

        Assert.Throws<ArgumentException>(
            () => Inscription.Creer(Guid.NewGuid(), Guid.NewGuid(), tarif, Fcfa(10_000m), Le20Mars, dureeSemaines: 0));
    }

    [Fact]
    public void Suspendre_reprendre_ou_terminer_ne_change_pas_ce_qui_est_du()
    {
        Inscription inscription = Inscrire(Le20Mars);

        inscription.Suspendre();
        inscription.Reprendre(new DateOnly(2027, 5, 1));
        inscription.Terminer(new DateOnly(2027, 5, 15));

        Assert.Equal(2, inscription.Echeances.Count);
        Assert.Equal(Fcfa(85_000m), inscription.ResteAPayer);
    }

    // ---------- Paiements ----------

    [Fact]
    public void Un_paiement_en_especes_est_enregistre_sans_reference()
    {
        Inscription inscription = Inscrire(Le20Mars);

        Paiement paiement = inscription.EnregistrerPaiement(Fcfa(85_000m), ModePaiement.Especes, "  ", Le20Mars);

        Assert.Null(paiement.Reference);
        Assert.False(paiement.EstAnnule);
        Assert.Same(paiement, Assert.Single(inscription.Paiements));
        Assert.Equal(Montant.Zero, inscription.ResteAPayer);
    }

    [Theory]
    [InlineData(ModePaiement.OrangeMoney)]
    [InlineData(ModePaiement.MtnMobileMoney)]
    [InlineData(ModePaiement.VirementBancaire)]
    public void Un_paiement_autre_qu_en_especes_sans_reference_est_refuse(ModePaiement mode)
    {
        Inscription inscription = Inscrire(Le20Mars);

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => inscription.EnregistrerPaiement(Fcfa(25_000m), mode, null, Le20Mars));

        Assert.Contains("référence", exception.Message);
        Assert.Empty(inscription.Paiements);
    }

    [Fact]
    public void Un_paiement_mobile_money_garde_sa_reference()
    {
        Inscription inscription = Inscrire(Le20Mars);

        Paiement paiement = inscription.EnregistrerPaiement(
            Fcfa(25_000m), ModePaiement.OrangeMoney, " MP270320.1542.A12345 ", Le20Mars);

        Assert.Equal("MP270320.1542.A12345", paiement.Reference);
    }

    [Fact]
    public void Un_paiement_de_zero_ou_sans_montant_est_refuse()
    {
        Inscription inscription = Inscrire(Le20Mars);

        Assert.Throws<ArgumentException>(
            () => inscription.EnregistrerPaiement(Montant.Zero, ModePaiement.Especes, null, Le20Mars));
        Assert.Throws<ArgumentNullException>(
            () => inscription.EnregistrerPaiement(null!, ModePaiement.Especes, null, Le20Mars));
    }

    [Fact]
    public void Un_paiement_partiel_solde_d_abord_les_frais_puis_le_niveau()
    {
        Inscription inscription = Inscrire(Le20Mars);

        inscription.EnregistrerPaiement(Fcfa(30_000m), ModePaiement.Especes, null, Le20Mars);

        IReadOnlyList<SituationEcheance> situation = inscription.Situation();
        Assert.True(situation[0].EstSoldee);
        Assert.Equal(Fcfa(20_000m), situation[1].MontantPaye);
        Assert.Equal(Fcfa(55_000m), situation[1].ResteAPayer);
        Assert.Equal(Fcfa(55_000m), inscription.ResteAPayer);
    }

    [Fact]
    public void Un_trop_percu_devient_une_avance()
    {
        Inscription inscription = Inscrire(Le20Mars);
        inscription.EnregistrerPaiement(Fcfa(90_000m), ModePaiement.Especes, null, Le20Mars);

        Assert.Equal(Fcfa(5_000m), inscription.Avance);
        Assert.Equal(Montant.Zero, inscription.ResteAPayer);
    }

    // ---------- Retards ----------

    [Fact]
    public void Le_prix_du_niveau_se_paie_librement_jusqu_a_la_fin_du_niveau_et_le_solde_est_en_retard_des_le_lendemain()
    {
        Inscription inscription = Inscrire(Le20Mars, frais: 0m);
        inscription.EnregistrerPaiement(Fcfa(20_000m), ModePaiement.Especes, null, new DateOnly(2027, 4, 2));

        // Le niveau finit le 12 juin : jusque-là, l'apprenant paie comme il veut.
        Assert.Empty(inscription.Impayes(new DateOnly(2027, 6, 12)));

        SituationEcheance retard = Assert.Single(inscription.Impayes(new DateOnly(2027, 6, 13)));
        Assert.Equal(TypeEcheance.PrixNiveau, retard.Echeance.Type);
        Assert.Equal(Fcfa(55_000m), retard.ResteAPayer);
    }

    [Fact]
    public void Des_frais_impayes_sont_en_retard_le_huitieme_jour()
    {
        Inscription inscription = Inscrire(Le20Mars);

        Assert.Empty(inscription.Impayes(new DateOnly(2027, 3, 27)));

        SituationEcheance retard = Assert.Single(inscription.Impayes(new DateOnly(2027, 3, 28)));
        Assert.Equal(TypeEcheance.FraisInscription, retard.Echeance.Type);
    }

    // ---------- Annulation ----------

    [Fact]
    public void Annuler_un_paiement_le_garde_dans_l_historique_et_recree_la_dette()
    {
        Inscription inscription = Inscrire(Le20Mars);
        Paiement paiement = inscription.EnregistrerPaiement(
            Fcfa(85_000m), ModePaiement.MtnMobileMoney, "MTN-123", Le20Mars);

        inscription.AnnulerPaiement(paiement.Id, "Transaction non reçue sur le compte MTN");

        Assert.True(paiement.EstAnnule);
        Assert.Equal("Transaction non reçue sur le compte MTN", paiement.MotifAnnulation);
        Assert.Single(inscription.Paiements);
        Assert.Equal(Fcfa(85_000m), inscription.ResteAPayer);
    }

    [Fact]
    public void Une_annulation_sans_motif_est_refusee()
    {
        Inscription inscription = Inscrire(Le20Mars);
        Paiement paiement = inscription.EnregistrerPaiement(Fcfa(85_000m), ModePaiement.Especes, null, Le20Mars);

        Assert.Throws<ArgumentException>(() => inscription.AnnulerPaiement(paiement.Id, " "));
        Assert.False(paiement.EstAnnule);
    }

    [Fact]
    public void Annuler_deux_fois_le_meme_paiement_est_refuse()
    {
        Inscription inscription = Inscrire(Le20Mars);
        Paiement paiement = inscription.EnregistrerPaiement(Fcfa(85_000m), ModePaiement.Especes, null, Le20Mars);
        inscription.AnnulerPaiement(paiement.Id, "Erreur de saisie");

        Assert.Throws<InvalidOperationException>(() => inscription.AnnulerPaiement(paiement.Id, "Encore"));
    }

    [Fact]
    public void Annuler_un_paiement_d_une_autre_inscription_est_refuse()
    {
        Inscription inscription = Inscrire(Le20Mars);

        Assert.Throws<InvalidOperationException>(() => inscription.AnnulerPaiement(Guid.NewGuid(), "Erreur"));
    }
}
