using Microsoft.EntityFrameworkCore;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Calendrier;
using Shwo.Domain.Examens;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Persistance;
using Shwo.Infrastructure.Persistance.Depots;

namespace Shwo.Infrastructure.Tests;

/// <summary>Les sessions relues de la vraie base, le compte des places et le verrou de la dernière place.</summary>
public sealed class SessionsPersistanceTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    private static readonly DateOnly Le6Janvier = new(2027, 1, 6);
    private static int _langues;

    private async Task<(Session Session, Examen Examen, Creneau Creneau)> PreparationAsync()
    {
        int n = Interlocked.Increment(ref _langues);
        Site akwa = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        Langue allemand = Langue.Creer($"Allemand {n}", new string(['s', (char)('a' + n)]));
        Examen goethe = Examen.Creer("Goethe-Zertifikat B1", "Goethe-Institut", allemand.Id, Niveau.B1);
        Creneau matin = Creneau.Creer($"Matin {n}", new TimeOnly(8, 0), new TimeOnly(10, 30));
        Session session = Session.CreerPreparation(akwa.Id, goethe, Le6Janvier, Le6Janvier.AddDays(42));
        session.Planifier(session.DateDebut, session.DateFin, 5);
        session.DefinirPlaces(12, 0);
        session.FixerPrix(Montant.Creer(40_000m));
        session.DefinirEmploiDuTemps(matin.Id, [DayOfWeek.Saturday, DayOfWeek.Monday]);
        await using ShwoDbContext db = postgres.NouveauContexte();
        db.AddRange(akwa, allemand, goethe, matin, session);
        await db.SaveChangesAsync();
        return (session, goethe, matin);
    }

    private static (Apprenant, Inscription) Inscrire(Session session, Examen examen)
    {
        Apprenant apprenant = Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, session.SiteId);
        return (apprenant, Inscription.CreerPourPreparation(apprenant.Id, session, examen, Le6Janvier));
    }

    [Fact]
    public async Task Une_session_est_relue_avec_ses_jours_et_ses_reglages()
    {
        (Session session, Examen goethe, Creneau matin) = await PreparationAsync();

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Session relue = (await new SessionDepot(lecture).TrouverAsync(session.Id, CancellationToken.None))!;

        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Saturday], relue.Jours);
        Assert.Equal((TypeSession.Preparation, goethe.Id, matin.Id), (relue.Type, relue.ExamenId, relue.CreneauId));
        Assert.Equal((12, 5, Montant.Creer(40_000m)), (relue.Places, relue.JoursRetardAdmis, relue.Prix));

        await using ShwoDbContext autreCentre = postgres.NouveauContexte(Guid.NewGuid());
        Assert.False(await autreCentre.Sessions.AnyAsync());
        Assert.False(await autreCentre.Examens.AnyAsync());
        Assert.False(await autreCentre.Creneaux.AnyAsync());
    }

    [Fact]
    public async Task Un_jour_ferme_est_relu_puis_efface_et_reste_dans_son_centre()
    {
        JourFerme conges = JourFerme.Creer("Congés", new(2027, 12, 20), new(2027, 12, 31));
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            new JourFermeDepot(db).Ajouter(conges);
            await db.SaveChangesAsync();
        }

        await using (ShwoDbContext autreCentre = postgres.NouveauContexte(Guid.NewGuid()))
        {
            Assert.Empty(await new JourFermeDepot(autreCentre).ListerAsync(CancellationToken.None));
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        JourFermeDepot depot = new(lecture);
        JourFerme relu = (await depot.TrouverAsync(conges.Id, CancellationToken.None))!;
        Assert.Equal(("Congés", conges.Debut, conges.Fin), (relu.Nom, relu.Debut, relu.Fin));

        depot.Supprimer(relu);
        await lecture.SaveChangesAsync();
        Assert.Null(await depot.TrouverAsync(conges.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Une_inscription_terminee_ne_compte_plus_dans_les_places()
    {
        (Session session, Examen goethe, _) = await PreparationAsync();
        (Apprenant a1, Inscription suspendue) = Inscrire(session, goethe);
        (Apprenant a2, Inscription terminee) = Inscrire(session, goethe);
        suspendue.Suspendre();
        terminee.Terminer(Le6Janvier);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.AddRange(a1, a2, suspendue, terminee);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        InscriptionDepot depot = new(lecture);
        Assert.Equal(1, await depot.CompterPlacesPrisesAsync(session.Id, CancellationToken.None));
        Assert.Equal(1, (await depot.PlacesPrisesAsync(session.SiteId, CancellationToken.None))[session.Id]);
        Assert.Equal(2, (await depot.ListerParSessionAsync(session.Id, CancellationToken.None)).Count);
        Assert.Equal("Goethe-Zertifikat B1", (await depot.TrouverAsync(suspendue.Id, CancellationToken.None))!.Examen);
    }

    [Fact]
    public async Task Le_second_guichet_attend_puis_voit_la_place_prise_par_le_premier()
    {
        (Session session, Examen goethe, _) = await PreparationAsync();
        await using ShwoDbContext premier = postgres.NouveauContexte();
        await using ShwoDbContext second = postgres.NouveauContexte();

        await using var transactionDuPremier = await premier.Database.BeginTransactionAsync();
        Session vue = (await new SessionDepot(premier).TrouverEtVerrouillerAsync(session.Id, CancellationToken.None))!;
        (Apprenant apprenant, Inscription inscription) = Inscrire(vue, goethe);
        premier.AddRange(apprenant, inscription);
        await premier.SaveChangesAsync();

        await using var transactionDuSecond = await second.Database.BeginTransactionAsync();
        Task<Session?> attente = new SessionDepot(second).TrouverEtVerrouillerAsync(session.Id, CancellationToken.None);
        await Task.Delay(300);
        Assert.False(attente.IsCompleted);

        await transactionDuPremier.CommitAsync();
        await attente;
        Assert.Equal(1, await new InscriptionDepot(second).CompterPlacesPrisesAsync(session.Id, CancellationToken.None));
    }
}
