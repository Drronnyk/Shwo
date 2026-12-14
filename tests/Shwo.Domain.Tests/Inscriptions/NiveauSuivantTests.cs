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
    public void Une_inscription_suspendue_terminee_ou_au_C2_n_est_pas_prete()
    {
        Inscription suspendue = Inscrire();
        Solder(suspendue);
        suspendue.Suspendre();
        Inscription terminee = Inscrire();
        Solder(terminee);
        terminee.Terminer(FinDuNiveau);
        Inscription c2 = Inscrire(Niveau.C2);
        Solder(c2);

        Assert.False(suspendue.EstPretePourLeNiveauSuivant(FinDuNiveau));
        Assert.False(terminee.EstPretePourLeNiveauSuivant(FinDuNiveau));
        Assert.False(c2.EstPretePourLeNiveauSuivant(FinDuNiveau));
    }
}
