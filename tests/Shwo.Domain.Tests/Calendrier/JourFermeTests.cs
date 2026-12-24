using Shwo.Domain.Calendrier;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;

namespace Shwo.Domain.Tests.Calendrier;

public class JourFermeTests
{
    // Du mercredi 6 janvier au mercredi 17 février 2027.
    private static Session Cours(params DayOfWeek[] jours)
    {
        Session session = Session.CreerCours(Guid.NewGuid(), Guid.NewGuid(), Niveau.A1, new DateOnly(2027, 1, 6), new DateOnly(2027, 2, 17));
        session.DefinirEmploiDuTemps(null, jours);
        return session;
    }

    private static JourFerme Ferme(DateOnly debut, DateOnly? fin = null) => JourFerme.Creer(" Congés ", debut, fin ?? debut);

    [Fact]
    public void Une_fermeture_a_un_nom_et_des_dates_dans_l_ordre()
    {
        JourFerme jour = Ferme(new(2027, 2, 11));
        Assert.Equal("Congés", jour.Nom);
        Assert.True(jour.Couvre(new(2027, 2, 11)));
        Assert.False(jour.Couvre(new(2027, 2, 12)));

        Assert.Throws<ArgumentException>(() => JourFerme.Creer(" ", new(2027, 2, 11), new(2027, 2, 11)));
        Assert.Throws<ArgumentException>(() => Ferme(default));
        Assert.Throws<ArgumentException>(() => Ferme(new(2027, 2, 11), new(2027, 2, 10)));
        Assert.Throws<ArgumentException>(() => jour.Modifier("Congés", new(2027, 2, 11), new(2029, 2, 11)));
        Assert.Equal(new DateOnly(2027, 2, 11), jour.Fin);
    }

    [Fact]
    public void Elle_touche_une_session_si_un_de_ses_cours_tombe_ce_jour_la()
    {
        JourFerme jeudi = Ferme(new(2027, 2, 11));

        Assert.True(jeudi.Touche(Cours(DayOfWeek.Thursday)));
        Assert.False(jeudi.Touche(Cours(DayOfWeek.Monday, DayOfWeek.Wednesday)));
        Assert.True(jeudi.Touche(Cours())); // jours pas encore choisis : on prévient
        Assert.True(Ferme(new(2027, 2, 11), new(2027, 2, 15)).Touche(Cours(DayOfWeek.Monday)));
    }

    [Fact]
    public void Elle_ne_touche_pas_une_session_pas_commencee_ou_deja_finie()
    {
        Assert.False(Ferme(new(2027, 1, 1)).Touche(Cours()));
        Assert.True(Ferme(new(2027, 1, 1), new(2027, 1, 6)).Touche(Cours()));
        Assert.True(Ferme(new(2027, 2, 16)).Touche(Cours()));
        Assert.False(Ferme(new(2027, 2, 17)).Touche(Cours()));
    }

    [Theory]
    [InlineData(2026, 4, 3, 5, 14)]
    [InlineData(2027, 3, 26, 5, 6)]
    [InlineData(2028, 4, 14, 5, 25)]
    public void Les_jours_feries_suivent_Paques_de_l_annee(int annee, int moisSaint, int jourSaint, int moisAscension, int jourAscension)
    {
        IReadOnlyList<(string Nom, DateOnly Date)> feries = JoursFeriesCameroun.De(annee);

        Assert.Equal(8, feries.Count);
        Assert.Equal(feries.OrderBy(f => f.Date), feries);
        Assert.Contains(("Vendredi saint", new DateOnly(annee, moisSaint, jourSaint)), feries);
        Assert.Contains(("Ascension", new DateOnly(annee, moisAscension, jourAscension)), feries);
        Assert.Contains(("Fête nationale", new DateOnly(annee, 5, 20)), feries);
    }

    [Fact]
    public void Une_annee_aberrante_est_refusee()
    {
        Assert.Throws<ArgumentException>(() => JoursFeriesCameroun.De(27));
    }
}
