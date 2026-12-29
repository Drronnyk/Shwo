using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Shwo.Domain.Apprenants;
using Shwo.Infrastructure.Persistance;
using Shwo.Infrastructure.Persistance.Depots;

namespace Shwo.Infrastructure.Tests;

/// <summary>La migration range les clients avec les apprenants : aucun client ni aucune vente ne doit se perdre.</summary>
public sealed class ClientsParmiLesApprenantsTests(BaseDeTestPostgres bdd) : IClassFixture<BaseDeTestPostgres>
{
    private const string Avant = "VentesComptoir";

    [Fact]
    public async Task Les_clients_deja_enregistres_gardent_leur_identifiant_et_leurs_ventes_dans_les_deux_sens()
    {
        await using ShwoDbContext db = bdd.NouveauContexte();
        IMigrator migrateur = db.GetService<IMigrator>();
        await migrateur.MigrateAsync(Avant);

        (Guid centre, Guid site, Guid client, Guid paul) = (bdd.CentreDeTest, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        (Guid venteClient, Guid ventePaul) = (Guid.NewGuid(), Guid.NewGuid());
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO sites ("Id", "Nom", "Ville", "Actif", "CentreId") VALUES ({site}, 'Akwa', 'Douala', TRUE, {centre});
            INSERT INTO clients ("Id", "Nom", "Prenom", "Telephone", "SiteId", "CentreId") VALUES ({client}, 'Eto', 'Rose', '+237699887766', {site}, {centre});
            INSERT INTO apprenants ("Id", "Nom", "Prenom", "Telephone", "LangueInterface", "SiteId", "CentreId")
                VALUES ({paul}, 'Ndongo', 'Paul', '+237677001122', 'Francais', {site}, {centre});
            INSERT INTO ventes_comptoir ("Id", "SiteId", "ApprenantId", "ClientId", "CentreId")
                VALUES ({venteClient}, {site}, NULL, {client}, {centre}), ({ventePaul}, {site}, {paul}, NULL, {centre});
            """);

        await migrateur.MigrateAsync();

        Apprenant rose = await db.Apprenants.AsNoTracking().SingleAsync(a => a.Id == client);
        Assert.Equal(("Rose", "Eto", "+237699887766", true), (rose.Prenom, rose.Nom, rose.Telephone.Valeur, rose.EstClient));
        Assert.False((await db.Apprenants.AsNoTracking().SingleAsync(a => a.Id == paul)).EstClient);
        Dictionary<Guid, Guid> acheteurs = await db.VentesComptoir.AsNoTracking().IgnoreAutoIncludes().ToDictionaryAsync(v => v.Id, v => v.ApprenantId);
        Assert.Equal((client, paul), (acheteurs[venteClient], acheteurs[ventePaul]));

        // Le forfait ne compte que Paul.
        Assert.Equal(1, (await new CompteurUsage(db).CompterAsync(centre, new DateOnly(2027, 1, 24), CancellationToken.None)).Etudiants);

        await migrateur.MigrateAsync(Avant);
        Assert.Equal(1, await db.Database.SqlQuery<int>($"""SELECT COUNT(*)::int AS "Value" FROM ventes_comptoir v JOIN clients c ON c."Id" = v."ClientId" """).SingleAsync());
        await migrateur.MigrateAsync();
    }
}
