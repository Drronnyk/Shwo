using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Plateforme;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests;

/// <summary>La facture d'un mois d'abonnement, et ce que son paiement ouvre.</summary>
public class FactureTests
{
    private static readonly DateOnly Echeance = new(2027, 1, 31);

    private static Facture Creer(decimal? tva = null, decimal montant = 35_000) => Facture.Emettre(
        12, Guid.NewGuid(), "Croissance", Montant.Creer(montant), tva, Echeance.AddDays(-7), Echeance);

    [Fact]
    public void Une_facture_nait_a_payer_avec_un_numero_lisible()
    {
        Facture facture = Creer();

        Assert.Equal("FAC-000012", facture.NumeroLisible);
        Assert.Equal(StatutFacture.APayer, facture.Statut);
        Assert.Null(facture.RegleeLe);
    }

    [Fact]
    public void Un_montant_nul_ou_une_tva_absurde_est_refuse()
    {
        Assert.Throws<ArgumentException>(() => Creer(montant: 0));
        Assert.Throws<ArgumentException>(() => Creer(tva: -1));
        Assert.Throws<ArgumentException>(() => Creer(tva: 100));
    }

    [Fact]
    public void La_tva_est_comprise_dans_le_montant()
    {
        // 35 000 TTC à 19,25 % : 29 350 hors taxes, 5 650 de TVA. La somme retombe toujours sur le total.
        Facture facture = Creer(tva: 19.25m);

        Assert.Equal((29_350m, 5_650m), (facture.HorsTaxe.Valeur, facture.Tva.Valeur));
        Assert.Equal((35_000m, 0m), (Creer().HorsTaxe.Valeur, Creer().Tva.Valeur));
    }

    [Fact]
    public void Une_facture_ne_se_regle_qu_une_fois_et_une_annulee_jamais()
    {
        Facture facture = Creer();
        facture.Regler(ModePaiement.OrangeMoney, " MP25 ", Echeance);
        Assert.Equal((StatutFacture.Reglee, Echeance, "MP25"), (facture.Statut, facture.RegleeLe, facture.Reference));
        Assert.Throws<InvalidOperationException>(() => facture.Regler(ModePaiement.Especes, null, Echeance));
        Assert.Throws<InvalidOperationException>(facture.Annuler);

        Facture annulee = Creer();
        annulee.Annuler();
        Assert.Throws<InvalidOperationException>(() => annulee.Regler(ModePaiement.Especes, null, Echeance));
    }

    [Theory]
    [InlineData("2027-01-25", "2027-01-31", "2027-02-28")] // en avance : le mois suivant s'enchaîne, aucun jour perdu
    [InlineData("2027-01-31", "2027-01-31", "2027-02-28")]
    [InlineData("2027-03-10", "2027-03-10", "2027-04-10")] // en retard : le mois part du paiement, le centre était bloqué
    public void Un_paiement_ouvre_un_mois_entier(string paiement, string debut, string fin)
    {
        Abonnement actuel = Abonnement.Creer(Guid.NewGuid(), new DateOnly(2027, 1, 1), Echeance);

        Abonnement suivant = actuel.Renouveler(DateOnly.Parse(paiement));

        Assert.Equal(Abonnement.Creer(actuel.ForfaitId, DateOnly.Parse(debut), DateOnly.Parse(fin)), suivant);
        Assert.NotEqual(EtatAbonnement.Termine, suivant.EtatLe(DateOnly.Parse(paiement)));
    }
}
