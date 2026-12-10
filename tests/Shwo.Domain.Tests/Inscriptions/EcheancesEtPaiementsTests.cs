using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Inscriptions;

public class EcheancesEtPaiementsTests
{
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);

    private static Montant Fcfa(decimal valeur) => Montant.Creer(valeur);

    /// <summary>Anglais B1 : mensualité 25 000 FCFA, frais d'inscription 10 000 FCFA.</summary>
    private static Inscription Inscrire(DateOnly dateDebut, decimal frais = 10_000m)
    {
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Fcfa(25_000m));
        return Inscription.Creer(Guid.NewGuid(), Guid.NewGuid(), tarif, Fcfa(frais), dateDebut);
    }

    private static List<DateOnly> DatesDesMensualites(Inscription inscription) =>
        inscription.Echeances
            .Where(e => e.Type == TypeEcheance.Mensualite)
            .Select(e => e.DateEcheance)
            .ToList();

    // ---------- Échéances ----------

    [Fact]
    public void A_l_inscription_les_frais_et_la_premiere_mensualite_sont_dus_le_jour_du_debut()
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
            mensualite =>
            {
                Assert.Equal(TypeEcheance.Mensualite, mensualite.Type);
                Assert.Equal(1, mensualite.Numero);
                Assert.Equal(Fcfa(25_000m), mensualite.MontantDu);
                Assert.Equal(Le20Mars, mensualite.DateEcheance);
            });
        Assert.Equal(Fcfa(35_000m), inscription.TotalDu);
    }

    [Fact]
    public void Sans_frais_d_inscription_seule_la_premiere_mensualite_est_due()
    {
        Inscription inscription = Inscrire(Le20Mars, frais: 0m);

        Echeance seule = Assert.Single(inscription.Echeances);
        Assert.Equal(TypeEcheance.Mensualite, seule.Type);
    }

    [Fact]
    public void Une_mensualite_est_due_a_chaque_jour_anniversaire()
    {
        Inscription inscription = Inscrire(Le20Mars);

        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 6, 20));

        Assert.Equal(
            [new(2027, 3, 20), new(2027, 4, 20), new(2027, 5, 20), new(2027, 6, 20)],
            DatesDesMensualites(inscription));
    }

    [Fact]
    public void Aucune_mensualite_n_est_due_avant_le_jour_anniversaire()
    {
        Inscription inscription = Inscrire(Le20Mars);

        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 4, 19));

        Assert.Single(DatesDesMensualites(inscription));
    }

    [Fact]
    public void Generer_deux_fois_le_meme_jour_ne_cree_pas_de_doublon()
    {
        Inscription inscription = Inscrire(Le20Mars);
        DateOnly le20Avril = new(2027, 4, 20);

        inscription.GenererEcheancesJusquAu(le20Avril);
        inscription.GenererEcheancesJusquAu(le20Avril);

        Assert.Equal(2, DatesDesMensualites(inscription).Count);
    }

    [Fact]
    public void Un_debut_le_31_donne_une_echeance_en_fin_de_mois_court_sans_decaler_les_suivantes()
    {
        Inscription inscription = Inscrire(new DateOnly(2027, 1, 31));

        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 3, 31));

        Assert.Equal(
            [new(2027, 1, 31), new(2027, 2, 28), new(2027, 3, 31)],
            DatesDesMensualites(inscription));
    }

    [Fact]
    public void Aucune_mensualite_n_est_generee_pendant_une_suspension()
    {
        Inscription inscription = Inscrire(Le20Mars);
        inscription.Suspendre();

        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 6, 20));

        Assert.Single(DatesDesMensualites(inscription));
    }

    [Fact]
    public void Une_reprise_apres_le_mois_paye_fixe_un_nouveau_jour_anniversaire()
    {
        Inscription inscription = Inscrire(Le20Mars);
        inscription.Suspendre();

        inscription.Reprendre(new DateOnly(2027, 6, 5));
        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 7, 5));

        Assert.Equal(
            [new(2027, 3, 20), new(2027, 6, 5), new(2027, 7, 5)],
            DatesDesMensualites(inscription));
    }

    [Fact]
    public void Une_reprise_pendant_le_mois_deja_facture_ne_refacture_pas_ce_mois()
    {
        Inscription inscription = Inscrire(Le20Mars);
        inscription.Suspendre();

        inscription.Reprendre(new DateOnly(2027, 4, 1));
        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 4, 20));

        Assert.Equal([new(2027, 3, 20), new(2027, 4, 20)], DatesDesMensualites(inscription));
    }

    [Fact]
    public void Une_inscription_terminee_ne_genere_plus_de_mensualite_mais_garde_ses_dettes()
    {
        Inscription inscription = Inscrire(Le20Mars);
        inscription.Terminer(new DateOnly(2027, 4, 1));

        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 8, 20));

        Assert.Single(DatesDesMensualites(inscription));
        Assert.Equal(Fcfa(35_000m), inscription.ResteAPayer);
    }

    [Fact]
    public void Terminer_a_une_date_passee_retire_les_mensualites_impayees_d_apres_la_fin()
    {
        // Aïcha s'inscrit le 20 mars, arrête fin juin sans prévenir ; la fin est saisie le 20 septembre.
        Inscription inscription = Inscrire(Le20Mars);
        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 9, 20));
        inscription.EnregistrerPaiement(Fcfa(110_000m), ModePaiement.Especes, null, new DateOnly(2027, 6, 20));

        inscription.Terminer(new DateOnly(2027, 6, 30));

        // Les mensualités de juillet, août et septembre, jamais payées, disparaissent.
        Assert.Equal(
            [new(2027, 3, 20), new(2027, 4, 20), new(2027, 5, 20), new(2027, 6, 20)],
            DatesDesMensualites(inscription));
        Assert.Equal(Montant.Zero, inscription.ResteAPayer);
    }

    [Fact]
    public void Terminer_garde_une_mensualite_d_apres_la_fin_deja_payee()
    {
        // L'apprenant avait payé juillet d'avance : ce paiement reste rattaché à sa mensualité.
        Inscription inscription = Inscrire(Le20Mars);
        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 8, 20));
        inscription.EnregistrerPaiement(Fcfa(135_000m), ModePaiement.Especes, null, new DateOnly(2027, 7, 1));

        inscription.Terminer(new DateOnly(2027, 6, 30));

        Assert.Equal(
            [new(2027, 3, 20), new(2027, 4, 20), new(2027, 5, 20), new(2027, 6, 20), new(2027, 7, 20)],
            DatesDesMensualites(inscription));
        Assert.Equal(Montant.Zero, inscription.ResteAPayer);
        Assert.Equal(Montant.Zero, inscription.Avance);
    }

    [Fact]
    public void Terminer_garde_les_frais_d_inscription_meme_impayes()
    {
        Inscription inscription = Inscrire(Le20Mars);
        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 5, 20));

        inscription.Terminer(Le20Mars);

        // Frais (10 000) + mensualité de mars (25 000) : le premier jour de cours est dû.
        Assert.Equal(Fcfa(35_000m), inscription.ResteAPayer);
    }

    // ---------- Paiements ----------

    [Fact]
    public void Un_paiement_en_especes_est_enregistre_sans_reference()
    {
        Inscription inscription = Inscrire(Le20Mars);

        Paiement paiement = inscription.EnregistrerPaiement(Fcfa(35_000m), ModePaiement.Especes, "  ", Le20Mars);

        Assert.Null(paiement.Reference);
        Assert.False(paiement.EstAnnule);
        Assert.Same(paiement, Assert.Single(inscription.Paiements));
        Assert.Equal(Montant.Zero, inscription.ResteAPayer);
    }

    [Theory]
    [InlineData(ModePaiement.OrangeMoney)]
    [InlineData(ModePaiement.MtnMobileMoney)]
    public void Un_paiement_mobile_money_sans_reference_est_refuse(ModePaiement mode)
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
    public void Un_paiement_partiel_solde_d_abord_l_echeance_la_plus_ancienne()
    {
        Inscription inscription = Inscrire(Le20Mars);

        inscription.EnregistrerPaiement(Fcfa(20_000m), ModePaiement.Especes, null, Le20Mars);

        IReadOnlyList<SituationEcheance> situation = inscription.Situation();
        Assert.True(situation[0].EstSoldee);
        Assert.Equal(Fcfa(10_000m), situation[1].MontantPaye);
        Assert.Equal(Fcfa(15_000m), situation[1].ResteAPayer);
        Assert.Equal(Fcfa(15_000m), inscription.ResteAPayer);
    }

    [Fact]
    public void Un_trop_percu_devient_une_avance_sur_le_mois_suivant()
    {
        Inscription inscription = Inscrire(Le20Mars);
        inscription.EnregistrerPaiement(Fcfa(60_000m), ModePaiement.Especes, null, Le20Mars);

        Assert.Equal(Fcfa(25_000m), inscription.Avance);

        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 4, 20));

        Assert.Equal(Montant.Zero, inscription.Avance);
        Assert.Equal(Montant.Zero, inscription.ResteAPayer);
    }

    // ---------- Impayés ----------

    [Fact]
    public void Une_echeance_non_reglee_devient_un_impaye_le_huitieme_jour()
    {
        Inscription inscription = Inscrire(Le20Mars, frais: 0m);
        inscription.EnregistrerPaiement(Fcfa(25_000m), ModePaiement.Especes, null, Le20Mars);
        inscription.GenererEcheancesJusquAu(new DateOnly(2027, 4, 20));

        Assert.Empty(inscription.Impayes(new DateOnly(2027, 4, 27)));

        SituationEcheance impaye = Assert.Single(inscription.Impayes(new DateOnly(2027, 4, 28)));
        Assert.Equal(new DateOnly(2027, 4, 20), impaye.Echeance.DateEcheance);
        Assert.Equal(Fcfa(25_000m), impaye.ResteAPayer);
    }

    [Fact]
    public void Une_echeance_partiellement_payee_reste_un_impaye_pour_le_solde()
    {
        Inscription inscription = Inscrire(Le20Mars, frais: 0m);
        inscription.EnregistrerPaiement(Fcfa(5_000m), ModePaiement.Especes, null, Le20Mars);

        SituationEcheance impaye = Assert.Single(inscription.Impayes(new DateOnly(2027, 3, 28)));

        Assert.Equal(Fcfa(20_000m), impaye.ResteAPayer);
    }

    // ---------- Annulation ----------

    [Fact]
    public void Annuler_un_paiement_le_garde_dans_l_historique_et_recree_la_dette()
    {
        Inscription inscription = Inscrire(Le20Mars);
        Paiement paiement = inscription.EnregistrerPaiement(
            Fcfa(35_000m), ModePaiement.MtnMobileMoney, "MTN-123", Le20Mars);

        inscription.AnnulerPaiement(paiement.Id, "Transaction non reçue sur le compte MTN");

        Assert.True(paiement.EstAnnule);
        Assert.Equal("Transaction non reçue sur le compte MTN", paiement.MotifAnnulation);
        Assert.Single(inscription.Paiements);
        Assert.Equal(Fcfa(35_000m), inscription.ResteAPayer);
    }

    [Fact]
    public void Une_annulation_sans_motif_est_refusee()
    {
        Inscription inscription = Inscrire(Le20Mars);
        Paiement paiement = inscription.EnregistrerPaiement(Fcfa(35_000m), ModePaiement.Especes, null, Le20Mars);

        Assert.Throws<ArgumentException>(() => inscription.AnnulerPaiement(paiement.Id, " "));
        Assert.False(paiement.EstAnnule);
    }

    [Fact]
    public void Annuler_deux_fois_le_meme_paiement_est_refuse()
    {
        Inscription inscription = Inscrire(Le20Mars);
        Paiement paiement = inscription.EnregistrerPaiement(Fcfa(35_000m), ModePaiement.Especes, null, Le20Mars);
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
