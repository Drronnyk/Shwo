using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Infrastructure.Persistance;
using Shwo.Infrastructure.Persistance.Depots;

namespace Shwo.Infrastructure.Tests;

public class PersonnelPersistanceTests(BaseDeTestPostgres postgres) : IClassFixture<BaseDeTestPostgres>
{
    private static readonly DateTimeOffset Arrivee = new(2027, 5, 20, 9, 30, 0, TimeSpan.Zero);

    private static MembrePersonnel Membre(RolePersonnel role, Guid? siteId, params Guid[] langues) => MembrePersonnel.Creer(
        "Abena", "Jules", Telephone.Creer("677123456"), $"jules-{Guid.NewGuid():N}@exemple.cm", role, siteId, langues, Arrivee);

    [Fact]
    public async Task Un_enseignant_est_relu_avec_ses_langues_et_sa_date_d_arrivee()
    {
        Site site = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        Guid anglais = Guid.NewGuid();
        Guid allemand = Guid.NewGuid();
        MembrePersonnel enseignant = Membre(RolePersonnel.Enseignant, site.Id, anglais, allemand);

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Sites.Add(site);
            new MembrePersonnelDepot(db).Ajouter(enseignant);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        MembrePersonnel? relu = await new MembrePersonnelDepot(lecture).TrouverAsync(enseignant.Id, CancellationToken.None);

        Assert.NotNull(relu);
        Assert.Equal(RolePersonnel.Enseignant, relu.Role);
        Assert.Equal(site.Id, relu.SiteId);
        Assert.Equal([anglais, allemand], relu.LanguesEnseignees);
        Assert.Equal(Arrivee, relu.ArriveLe);
        Assert.True(relu.Actif);
    }

    [Fact]
    public async Task La_liste_d_un_site_contient_son_personnel_et_les_directeurs()
    {
        Site akwa = Site.Creer($"Akwa {Guid.NewGuid():N}", "Douala");
        Site bastos = Site.Creer($"Bastos {Guid.NewGuid():N}", "Yaoundé");
        MembrePersonnel directeur = Membre(RolePersonnel.Directeur, null);
        MembrePersonnel secretaire = Membre(RolePersonnel.Secretaire, akwa.Id);
        MembrePersonnel ailleurs = Membre(RolePersonnel.Secretaire, bastos.Id);

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            db.Sites.AddRange(akwa, bastos);
            db.MembresPersonnel.AddRange(directeur, secretaire, ailleurs);
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        IReadOnlyList<MembrePersonnel> liste = await new MembrePersonnelDepot(lecture).ListerParSiteAsync(akwa.Id, CancellationToken.None);

        Assert.Contains(liste, m => m.Id == directeur.Id);
        Assert.Contains(liste, m => m.Id == secretaire.Id);
        Assert.DoesNotContain(liste, m => m.Id == ailleurs.Id);
    }
}
