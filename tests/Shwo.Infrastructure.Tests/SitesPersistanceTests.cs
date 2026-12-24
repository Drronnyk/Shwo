using Microsoft.EntityFrameworkCore;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Infrastructure.Tests;

/// <summary>Les informations d'un site, ses horaires (table sites_horaires) et sa fermeture, relus de la vraie base.</summary>
public sealed class SitesPersistanceTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    [Fact]
    public async Task Un_site_est_relu_avec_ses_coordonnees_son_responsable_et_ses_horaires()
    {
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        MembrePersonnel esther = MembrePersonnel.Creer(
            "Ngo", "Esther", Telephone.Creer("677000111"), null, RolePersonnel.Secretaire, site.Id, [], DateTimeOffset.UtcNow);
        site.ModifierCoordonnees("Rue Joss", Telephone.Creer("233 42 00 00"));
        site.DefinirHoraires(
        [
            HoraireOuverture.Creer(DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(13, 0)),
            HoraireOuverture.Creer(DayOfWeek.Monday, new TimeOnly(7, 30), new TimeOnly(18, 15)),
        ]);
        await using (var db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            db.MembresPersonnel.Add(esther);
            await db.SaveChangesAsync();

            // Comme à l'écran : le responsable se choisit pour un site qui existe déjà, parmi son personnel.
            site.DefinirResponsable(esther.Id);
            await db.SaveChangesAsync();
        }

        await using var lecture = postgres.NouveauContexte();
        Site relu = await lecture.Sites.SingleAsync(s => s.Id == site.Id);

        Assert.Equal(("Rue Joss", Telephone.Creer("+237233420000"), esther.Id, true), (relu.Adresse, relu.Telephone, relu.ResponsableId, relu.Actif));
        Assert.Equal(
            [(DayOfWeek.Monday, new TimeOnly(7, 30), new TimeOnly(18, 15)), (DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(13, 0))],
            relu.Horaires.Select(h => (h.Jour, h.Ouverture, h.Fermeture)));
    }

    [Fact]
    public async Task Les_horaires_remplaces_et_la_fermeture_sont_enregistres()
    {
        Site site = Site.Creer($"Bastos {Guid.NewGuid():N}", "Yaoundé");
        site.DefinirHoraires([HoraireOuverture.Creer(DayOfWeek.Monday, new TimeOnly(8, 0), new TimeOnly(18, 0))]);
        await using (var db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            await db.SaveChangesAsync();
        }

        await using (var db = postgres.NouveauContexte())
        {
            Site modifie = await db.Sites.SingleAsync(s => s.Id == site.Id);
            modifie.DefinirHoraires([HoraireOuverture.Creer(DayOfWeek.Friday, new TimeOnly(9, 0), new TimeOnly(17, 0))]);
            modifie.Fermer();
            await db.SaveChangesAsync();
        }

        await using var lecture = postgres.NouveauContexte();
        Site relu = await lecture.Sites.SingleAsync(s => s.Id == site.Id);
        Assert.False(relu.Actif);
        Assert.Equal([DayOfWeek.Friday], relu.Horaires.Select(h => h.Jour));
    }

    [Fact]
    public async Task La_position_est_relue_remplacee_puis_retiree()
    {
        Site site = Site.Creer($"Bonapriso {Guid.NewGuid():N}", "Douala");
        await using (var db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            await db.SaveChangesAsync();
        }

        // Chaque étape repart d'un contexte neuf, comme une requête HTTP.
        foreach (PositionGeographique? position in new[]
        {
            PositionGeographique.Creer(4.023456m, 9.701234m), PositionGeographique.Creer(-4.5m, -9.25m), null,
        })
        {
            await using (var db = postgres.NouveauContexte())
            {
                (await db.Sites.SingleAsync(s => s.Id == site.Id)).Localiser("GA", "Libreville", position);
                await db.SaveChangesAsync();
            }

            await using var lecture = postgres.NouveauContexte();
            Site relu = await lecture.Sites.SingleAsync(s => s.Id == site.Id);
            Assert.Equal(("GA", "Libreville", position), (relu.Pays, relu.Ville, relu.Position));
        }
    }
}
