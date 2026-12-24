using Shwo.Domain.Examens;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Sessions;

/// <summary>Qui peut encore s'inscrire, et ce qui arrive aux inscrits quand la session bouge.</summary>
public class SessionTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Allemand = Guid.NewGuid();
    private static readonly DateOnly Le6Janvier = new(2027, 1, 6);
    private static readonly DateOnly Le17Fevrier = new(2027, 2, 17);

    private static Session A1(Guid? site = null) =>
        Session.CreerCours(site ?? Akwa, Allemand, Niveau.A1, Le6Janvier, Le17Fevrier);

    private static Inscription Inscrire(Session session, DateOnly arrivee) => Inscription.CreerPourCours(
        Guid.NewGuid(), session, Tarif.Creer(session.LangueId, session.SiteId, session.Niveau, Montant.Creer(105_000m)), Montant.Creer(10_000m), arrivee);

    [Fact]
    public void Sans_delai_on_s_inscrit_jusqu_au_premier_jour_compris()
    {
        Session session = A1();

        Assert.Null(session.RefusInscription(Le6Janvier.AddDays(-60), 0));
        Assert.Null(session.RefusInscription(Le6Janvier, 0));
        Assert.Contains("n'admet pas de retardataire", session.RefusInscription(Le6Janvier.AddDays(1), 0));
    }

    [Fact]
    public void Sans_nombre_de_places_il_n_y_a_pas_de_limite()
    {
        Session session = A1();
        Assert.Null(session.RefusInscription(Le6Janvier, 400));

        session.DefinirPlaces(15, placesPrises: 3);
        Assert.Null(session.RefusInscription(Le6Janvier, 14));
        Assert.Contains("complète (15 places)", session.RefusInscription(Le6Janvier, 15));
    }

    [Fact]
    public void On_ne_descend_pas_sous_les_places_prises()
    {
        Session session = A1();

        InvalidOperationException erreur = Assert.Throws<InvalidOperationException>(() => session.DefinirPlaces(5, placesPrises: 6));

        Assert.Contains("6 places sont déjà prises", erreur.Message);
        Assert.Throws<ArgumentException>(() => session.DefinirPlaces(0, placesPrises: 0));
    }

    [Fact]
    public void Des_inscriptions_fermees_se_rouvrent()
    {
        Session session = A1();
        session.FermerInscriptions();
        Assert.Contains("fermées", session.RefusInscription(Le6Janvier, 0));

        session.RouvrirInscriptions();
        Assert.Null(session.RefusInscription(Le6Janvier, 0));
    }

    [Theory]
    [InlineData(0, 0)]     // finit le jour même
    [InlineData(-7, 0)]    // finit avant de commencer
    [InlineData(800, 0)]   // plus de deux ans
    [InlineData(42, -1)]
    [InlineData(42, 42)]   // des retardataires admis après la fin
    public void Des_dates_impossibles_sont_refusees(int jours, int retard)
    {
        Session session = A1();

        Assert.Throws<ArgumentException>(() => session.Planifier(Le6Janvier, Le6Janvier.AddDays(jours), retard));
        Assert.Equal(Le17Fevrier, session.DateFin);
    }

    [Fact]
    public void Une_preparation_prend_la_langue_et_le_niveau_de_l_examen_et_attend_son_prix()
    {
        Examen goethe = Examen.Creer("Goethe-Zertifikat B1", "Goethe-Institut", Allemand, Niveau.B1);
        Session session = Session.CreerPreparation(Akwa, goethe, Le6Janvier, Le17Fevrier);

        Assert.Equal((TypeSession.Preparation, Allemand, Niveau.B1, goethe.Id), (session.Type, session.LangueId, session.Niveau, session.ExamenId));
        Assert.Contains("pas encore de prix", session.RefusInscription(Le6Janvier, 0));
        session.FixerPrix(Montant.Creer(40_000m));
        Assert.Null(session.RefusInscription(Le6Janvier, 0));
        Assert.Throws<InvalidOperationException>(() => A1().FixerPrix(Montant.Creer(40_000m)));

        goethe.Retirer();
        Assert.Throws<InvalidOperationException>(() => Session.CreerPreparation(Akwa, goethe, Le6Janvier, Le17Fevrier));
    }

    [Fact]
    public void Les_jours_de_cours_sont_ranges_du_lundi_au_dimanche_sans_doublon()
    {
        Session session = A1();

        session.DefinirEmploiDuTemps(null, [DayOfWeek.Sunday, DayOfWeek.Wednesday, DayOfWeek.Monday, DayOfWeek.Wednesday]);

        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Sunday], session.Jours);
    }

    [Fact]
    public void Les_inscrits_suivent_les_nouvelles_dates_sauf_le_retardataire_et_le_dossier_termine()
    {
        Session session = A1();
        Inscription aLHeure = Inscrire(session, Le6Janvier.AddDays(-10));
        Inscription enRetard = Inscrire(session, Le6Janvier.AddDays(12));
        Inscription terminee = Inscrire(session, Le6Janvier);
        terminee.Terminer(Le6Janvier.AddDays(3));

        session.Planifier(new DateOnly(2027, 1, 11), new DateOnly(2027, 2, 22), 0);
        foreach (Inscription i in new[] { aLHeure, enRetard, terminee })
        {
            i.SuivreSession(session, Le6Janvier);
        }

        Assert.Equal((new DateOnly(2027, 1, 11), new DateOnly(2027, 2, 22)), (aLHeure.DateDebut, aLHeure.DateFinNiveau));
        Assert.Equal([new DateOnly(2027, 1, 11), new DateOnly(2027, 2, 22)], aLHeure.Echeances.Select(e => e.DateEcheance));
        Assert.Equal((new DateOnly(2027, 1, 18), new DateOnly(2027, 2, 22)), (enRetard.DateDebut, enRetard.DateFinNiveau));
        Assert.Equal((Le6Janvier, Le17Fevrier), (terminee.DateDebut, terminee.DateFinNiveau));
    }

    [Fact]
    public void Passer_du_matin_au_soir_ne_change_que_la_session()
    {
        Session matin = A1();
        Session soir = A1();
        Inscription inscription = Inscrire(matin, Le6Janvier);
        inscription.EnregistrerPaiement(Montant.Creer(50_000m), ModePaiement.Especes, null, Le6Janvier);

        inscription.ChangerDeCreneau(matin, soir);

        Assert.Equal(soir.Id, inscription.SessionId);
        Assert.Equal((Le6Janvier, Montant.Creer(65_000m)), (inscription.DateDebut, inscription.ResteAPayer));
    }

    [Fact]
    public void On_ne_passe_pas_a_une_session_d_autres_dates_d_un_autre_site_ou_d_un_autre_niveau()
    {
        Session matin = A1();
        Inscription inscription = Inscrire(matin, Le6Janvier);
        Session enMars = Session.CreerCours(Akwa, Allemand, Niveau.A1, new DateOnly(2027, 3, 3), new DateOnly(2027, 4, 14));
        Session enA2 = Session.CreerCours(Akwa, Allemand, Niveau.A2, Le6Janvier, Le17Fevrier);

        Assert.All([enMars, enA2, A1(site: Guid.NewGuid()), matin], autre =>
            Assert.Throws<InvalidOperationException>(() => inscription.ChangerDeCreneau(matin, autre)));
        Assert.Equal(matin.Id, inscription.SessionId);
    }

    [Fact]
    public void Un_creneau_a_un_nom_et_finit_apres_avoir_commence()
    {
        Creneau matin = Creneau.Creer(" Matin ", new TimeOnly(8, 0), new TimeOnly(10, 30));

        Assert.Equal("Matin", matin.Nom);
        Assert.Throws<ArgumentException>(() => Creneau.Creer("Soir", new TimeOnly(19, 0), new TimeOnly(17, 0)));
        Assert.Throws<ArgumentException>(() => matin.Modifier("", new TimeOnly(8, 0), new TimeOnly(9, 0)));
    }
}
