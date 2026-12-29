using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Inscriptions;

/// <summary>Une inscription faite par erreur s'annule : plus rien n'est dû, et elle garde son motif.</summary>
public class AnnulationInscriptionTests
{
    private static readonly DateOnly Debut = new(2027, 3, 20);
    private static readonly DateOnly Aujourdhui = new(2027, 3, 10);

    private readonly Inscription _inscription = Inscription.Creer(
        Guid.NewGuid(), Guid.NewGuid(), Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.A1, Montant.Creer(105_000m)),
        Montant.Creer(10_000m), Debut, 12);

    [Fact]
    public void Plus_rien_n_est_du_meme_avant_le_debut_des_cours()
    {
        _inscription.Annuler(" Mauvais niveau ", Aujourdhui);

        Assert.Equal((StatutInscription.Annulee, "Mauvais niveau", Aujourdhui), (_inscription.Statut, _inscription.MotifAnnulation, _inscription.AnnuleeLe));
        Assert.Equal((Montant.Zero, Montant.Zero), (_inscription.TotalDu, _inscription.ResteAPayer));
        Assert.Empty(_inscription.Situation());
        Assert.Empty(_inscription.Impayes(Debut.AddYears(1)));
        Assert.False(_inscription.EstPretePourLeNiveauSuivant(Debut.AddYears(1)));
        Assert.False(_inscription.EstOuverte);
    }

    [Fact]
    public void Une_inscription_suspendue_ou_terminee_s_annule_aussi()
    {
        _inscription.Suspendre();
        _inscription.Terminer(Debut);

        _inscription.Annuler("Inscrit deux fois", Debut);

        Assert.Equal(Montant.Zero, _inscription.ResteAPayer);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Le_motif_est_obligatoire(string motif)
    {
        Assert.Throws<ArgumentException>(() => _inscription.Annuler(motif, Aujourdhui));
        Assert.Equal(StatutInscription.Active, _inscription.Statut);
    }

    [Fact]
    public void Les_paiements_valides_s_annulent_d_abord()
    {
        Paiement paiement = _inscription.EnregistrerPaiement(Montant.Creer(20_000m), ModePaiement.Especes, null, Aujourdhui);

        InvalidOperationException refus = Assert.Throws<InvalidOperationException>(() => _inscription.Annuler("Erreur", Aujourdhui));
        Assert.Contains("paiements", refus.Message);

        _inscription.AnnulerPaiement(paiement.Id, "Remboursé");
        _inscription.Annuler("Erreur", Aujourdhui);
        Assert.Equal(StatutInscription.Annulee, _inscription.Statut);
    }

    [Fact]
    public void Un_livre_compris_deja_remis_se_reprend_d_abord()
    {
        LivreCompris livre = _inscription.ComprendreLivre(Guid.NewGuid(), "Menschen A1");
        _inscription.RemettreLivre(livre.Id, Aujourdhui);

        InvalidOperationException refus = Assert.Throws<InvalidOperationException>(() => _inscription.Annuler("Erreur", Aujourdhui));
        Assert.Contains("Menschen A1", refus.Message);

        _inscription.AnnulerRemiseLivre(livre.Id);
        _inscription.Annuler("Erreur", Aujourdhui);
        Assert.Throws<InvalidOperationException>(() => _inscription.RemettreLivre(livre.Id, Aujourdhui));
    }

    [Fact]
    public void Une_inscription_annulee_ne_change_plus()
    {
        _inscription.Annuler("Erreur", Aujourdhui);

        Assert.Throws<InvalidOperationException>(() => _inscription.Annuler("Encore", Aujourdhui));
        Assert.Throws<InvalidOperationException>(_inscription.Suspendre);
        Assert.Throws<InvalidOperationException>(() => _inscription.Reprendre(Debut));
        Assert.Throws<InvalidOperationException>(() => _inscription.Terminer(Debut));
        Assert.Throws<InvalidOperationException>(
            () => _inscription.EnregistrerPaiement(Montant.Creer(1_000m), ModePaiement.Especes, null, Aujourdhui));
        Assert.Throws<InvalidOperationException>(
            () => _inscription.VendreDocument(Guid.NewGuid(), "Menschen", Montant.Creer(1_000m), 1, ModePaiement.Especes, null, Aujourdhui));
    }
}
