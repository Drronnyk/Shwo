using Shwo.Domain.Centres;

namespace Shwo.Domain.Tests.Centres;

/// <summary>L'abonnement d'un centre : un forfait, une date de début, une échéance, et trois rappels avant elle.</summary>
public class AbonnementTests
{
    private static readonly Guid Croissance = Guid.NewGuid();
    private static readonly DateOnly Debut = new(2027, 1, 1);
    private static readonly DateOnly Fin = new(2027, 1, 31);

    private static Centre CentreAbonne()
    {
        Centre centre = Centre.Creer("Goethe Douala", DateTimeOffset.UtcNow);
        centre.Abonner(Abonnement.Creer(Croissance, Debut, Fin));
        return centre;
    }

    [Fact]
    public void Un_centre_commence_sans_abonnement_et_n_a_rien_a_rappeler()
    {
        Centre centre = Centre.Creer("BingDeutsch", DateTimeOffset.UtcNow);

        Assert.Null(centre.Abonnement);
        Assert.False(centre.RappelAEnvoyer(Fin));
        Assert.True(centre.Actif);
    }

    [Fact]
    public void Un_abonnement_a_un_forfait_et_deux_dates_dans_l_ordre()
    {
        Assert.Throws<ArgumentException>(() => Abonnement.Creer(Guid.Empty, Debut, Fin));
        Assert.Throws<ArgumentException>(() => Abonnement.Creer(Croissance, default, Fin));
        Assert.Throws<ArgumentException>(() => Abonnement.Creer(Croissance, Debut, Debut));
        Assert.Throws<ArgumentException>(() => Abonnement.Creer(Croissance, Fin, Debut));
    }

    [Theory]
    [InlineData("2026-12-31", EtatAbonnement.AVenir, 31)]
    [InlineData("2027-01-01", EtatAbonnement.EnCours, 30)]
    [InlineData("2027-01-23", EtatAbonnement.EnCours, 8)]
    [InlineData("2027-01-24", EtatAbonnement.BientotFini, 7)]
    [InlineData("2027-01-30", EtatAbonnement.BientotFini, 1)]
    [InlineData("2027-01-31", EtatAbonnement.Termine, 0)]
    [InlineData("2027-02-01", EtatAbonnement.Termine, -1)]
    public void L_etat_se_lit_dans_les_dates_et_tout_s_arrete_le_jour_de_l_echeance(string jour, EtatAbonnement etat, int joursRestants)
    {
        Abonnement abonnement = Abonnement.Creer(Croissance, Debut, Fin);

        Assert.Equal(etat, abonnement.EtatLe(DateOnly.Parse(jour)));
        Assert.Equal(joursRestants, abonnement.JoursRestantsLe(DateOnly.Parse(jour)));
    }

    [Fact]
    public void Les_rappels_partent_a_sept_jours_trois_jours_et_la_veille_une_fois_chacun()
    {
        Centre centre = CentreAbonne();
        List<int> rappels = [];

        for (DateOnly jour = Debut; jour <= Fin.AddDays(3); jour = jour.AddDays(1))
        {
            if (centre.RappelAEnvoyer(jour))
            {
                centre.NoterRappelEnvoye(jour);
                rappels.Add(Fin.DayNumber - jour.DayNumber);
                Assert.False(centre.RappelAEnvoyer(jour));
            }
        }

        Assert.Equal([7, 3, 1], rappels);
    }

    [Fact]
    public void Des_rappels_manques_se_rattrapent_en_un_seul()
    {
        Centre centre = CentreAbonne();

        // Personne n'a réveillé l'API entre J-7 et J-2 : un seul e-mail part, puis celui de la veille.
        Assert.True(centre.RappelAEnvoyer(Fin.AddDays(-2)));
        centre.NoterRappelEnvoye(Fin.AddDays(-2));
        Assert.False(centre.RappelAEnvoyer(Fin.AddDays(-2)));
        Assert.True(centre.RappelAEnvoyer(Fin.AddDays(-1)));
    }

    [Fact]
    public void Un_renouvellement_redonne_droit_aux_rappels_mais_pas_un_simple_changement_de_forfait()
    {
        Centre centre = CentreAbonne();
        centre.NoterRappelEnvoye(Fin.AddDays(-7));

        centre.Abonner(Abonnement.Creer(Guid.NewGuid(), Debut, Fin));
        Assert.False(centre.RappelAEnvoyer(Fin.AddDays(-6)));

        DateOnly suivante = Fin.AddMonths(1);
        centre.Abonner(Abonnement.Creer(Croissance, Debut, suivante));
        Assert.False(centre.RappelAEnvoyer(Fin.AddDays(-3)));
        Assert.True(centre.RappelAEnvoyer(suivante.AddDays(-7)));
    }

    [Fact]
    public void Un_centre_suspendu_ne_recoit_pas_de_rappel()
    {
        Centre centre = CentreAbonne();
        centre.Suspendre();

        Assert.False(centre.RappelAEnvoyer(Fin.AddDays(-7)));
    }
}
