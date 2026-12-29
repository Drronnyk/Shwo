using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Inscriptions;

/// <summary>
/// Le passage au niveau suivant : proposé seulement quand le niveau est fini ET entièrement payé,
/// et jamais au-delà du C2.
/// </summary>
public class NiveauSuivantTests
{
    // Début le 20 mars, 12 semaines : niveau fini le 12 juin. 85 000 dus en tout (75 000 + 10 000 de frais).
    private static readonly DateOnly Le20Mars = new(2027, 3, 20);
    private static readonly DateOnly FinDuNiveau = new(2027, 6, 12);

    private static Inscription Inscrire(Niveau niveau = Niveau.B1)
    {
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), niveau, Montant.Creer(75_000m));
        return Inscription.Creer(Guid.NewGuid(), Guid.NewGuid(), tarif, Montant.Creer(10_000m), Le20Mars, dureeSemaines: 12);
    }

    private static void Solder(Inscription inscription) =>
        inscription.EnregistrerPaiement(Montant.Creer(85_000m), ModePaiement.Especes, null, Le20Mars);

    [Theory]
    [InlineData(Niveau.A1, Niveau.A2)]
    [InlineData(Niveau.B2, Niveau.C1)]
    [InlineData(Niveau.C1, Niveau.C2)]
    public void Chaque_niveau_a_un_suivant_sauf_le_C2(Niveau niveau, Niveau suivant)
    {
        Assert.Equal(suivant, niveau.Suivant());
        Assert.Null(Niveau.C2.Suivant());
    }

    [Fact]
    public void Un_niveau_fini_et_solde_est_pret_pour_le_suivant_des_le_jour_de_sa_fin()
    {
        Inscription inscription = Inscrire();
        Solder(inscription);

        Assert.False(inscription.EstPretePourLeNiveauSuivant(FinDuNiveau.AddDays(-1)));
        Assert.True(inscription.EstPretePourLeNiveauSuivant(FinDuNiveau));
    }

    [Fact]
    public void Un_niveau_fini_mais_pas_solde_n_est_pas_pret()
    {
        Inscription inscription = Inscrire();
        inscription.EnregistrerPaiement(Montant.Creer(80_000m), ModePaiement.Especes, null, Le20Mars);

        Assert.False(inscription.EstPretePourLeNiveauSuivant(FinDuNiveau.AddDays(30)));
    }

    [Fact]
    public void Une_inscription_suspendue_arretee_en_route_ou_au_C2_n_est_pas_prete()
    {
        Inscription suspendue = Inscrire();
        Solder(suspendue);
        suspendue.Suspendre();
        Inscription terminee = Inscrire();
        Solder(terminee);
        terminee.Terminer(FinDuNiveau.AddDays(-1));
        Inscription c2 = Inscrire(Niveau.C2);
        Solder(c2);

        Assert.False(suspendue.EstPretePourLeNiveauSuivant(FinDuNiveau));
        Assert.False(terminee.EstPretePourLeNiveauSuivant(FinDuNiveau));
        Assert.False(c2.EstPretePourLeNiveauSuivant(FinDuNiveau));
    }

    [Fact]
    public void Un_dossier_termine_apres_le_niveau_entier_reste_pret_pour_le_suivant()
    {
        Inscription terminee = Inscrire();
        Solder(terminee);
        terminee.Terminer(FinDuNiveau);

        Assert.True(terminee.EstPretePourLeNiveauSuivant(FinDuNiveau.AddDays(60)));
    }

    [Fact]
    public void Le_lendemain_de_la_fin_le_niveau_est_fini_et_le_dossier_n_est_plus_en_cours()
    {
        Inscription inscription = Inscrire();

        Assert.False(inscription.NiveauFini(FinDuNiveau));
        Assert.True(inscription.NiveauFini(FinDuNiveau.AddDays(1)));
        Assert.False(inscription.EstEnCours(FinDuNiveau.AddDays(1)));

        inscription.Suspendre();
        Assert.False(inscription.NiveauFini(FinDuNiveau.AddDays(1)));
        Assert.True(inscription.EstEnCours(FinDuNiveau.AddDays(1)));
    }

    private static Inscription Suite(Inscription avant)
    {
        Tarif tarif = Tarif.Creer(avant.LangueId, avant.SiteId, Niveau.B2, Montant.Creer(90_000m));
        return Inscription.Creer(avant.ApprenantId, avant.SiteId, tarif, Montant.Zero, FinDuNiveau, 10);
    }

    private static (Inscription B1, Inscription B2) PasserAvec20000DAvance()
    {
        Inscription b1 = Inscrire();
        b1.EnregistrerPaiement(Montant.Creer(105_000m), ModePaiement.Especes, null, Le20Mars);
        Inscription b2 = Suite(b1);
        b1.ContinuerDans(b2);
        return (b1, b2);
    }

    [Fact]
    public void L_avance_passe_sur_le_niveau_suivant_sans_etre_encaissee_deux_fois()
    {
        (Inscription b1, Inscription b2) = PasserAvec20000DAvance();

        Assert.Equal((StatutInscription.Terminee, FinDuNiveau), (b1.Statut, b1.DateFin));
        Assert.Equal((Montant.Zero, Montant.Zero, Montant.Creer(20_000m)), (b1.Avance, b1.ResteAPayer, b1.AvanceReportee));
        Assert.Equal((Montant.Creer(20_000m), Montant.Creer(70_000m)), (b2.AvanceRecue, b2.ResteAPayer));
        Assert.Equal(b1.Id, b2.PrecedenteId);
        // La caisse n'a reçu l'argent qu'une fois, sur le B1.
        Assert.Equal((Montant.Creer(105_000m), Montant.Zero), (b1.TotalPaye, b2.TotalPaye));
        Assert.Equal(Montant.Creer(20_000m), b2.Situation()[0].MontantPaye);
    }

    [Fact]
    public void Annuler_le_niveau_suivant_rend_l_avance_a_l_ancien_dossier()
    {
        (Inscription b1, Inscription b2) = PasserAvec20000DAvance();

        b2.Annuler("Erreur", FinDuNiveau);
        b1.ReprendreAvance(b2);

        Assert.Equal((Montant.Creer(20_000m), Montant.Zero), (b1.Avance, b1.AvanceReportee));
        Assert.Equal(Montant.Zero, b2.AvanceRecue);
        Assert.True(b1.EstPretePourLeNiveauSuivant(FinDuNiveau));
    }

    [Fact]
    public void Un_paiement_dont_l_avance_est_deja_partie_ne_s_annule_plus_seul()
    {
        (Inscription b1, _) = PasserAvec20000DAvance();

        Assert.Throws<InvalidOperationException>(() => b1.AnnulerPaiement(b1.Paiements[0].Id, "Erreur"));
        Assert.Throws<InvalidOperationException>(() => b1.Annuler("Erreur", FinDuNiveau));
    }

    [Fact]
    public void On_ne_continue_que_dans_le_niveau_suivant_du_meme_apprenant() =>
        Assert.Throws<ArgumentException>(() => Inscrire().ContinuerDans(Inscrire(Niveau.B2)));
}
