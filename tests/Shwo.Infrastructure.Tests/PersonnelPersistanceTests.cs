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
    public async Task Une_fiche_ancienne_se_relit_sans_dossier_puis_se_complete()
    {
        MembrePersonnel ancien = Membre(RolePersonnel.Directeur, null);
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            new MembrePersonnelDepot(db).Ajouter(ancien);
            await db.SaveChangesAsync();
        }

        DossierPersonnel dossier = new()
        {
            Piece = PieceIdentite.Creer(TypePiece.Passeport, "AB123", new DateOnly(2030, 1, 1)),
            Contrat = Contrat.Creer(TypeContrat.Cdd, new DateOnly(2027, 1, 4), new DateOnly(2027, 12, 31)),
            EtatCivil = EtatCivil.Creer(null, null, Sexe.Masculin, "CM", "Douala", null, new DateOnly(2027, 5, 20)),
            NiveauEtudes = NiveauEtudes.Licence,
            AnneesExperience = 4,
            Paie = Paie.Creer(ModeRemuneration.Mensuel, Montant.Creer(250_000), "CNPS-1", Telephone.Creer("677123456"), null),
            Urgence = ContactUrgence.Creer("Paul", null, Telephone.Creer("+33612345678")),
        };
        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            MembrePersonnel relu = (await new MembrePersonnelDepot(db).TrouverAsync(ancien.Id, CancellationToken.None))!;
            Assert.Null(relu.Piece);
            Assert.Null(relu.Contrat);
            Assert.Null(relu.EtatCivil);
            Assert.Null(relu.Paie);
            Assert.Null(relu.Urgence);
            Assert.Empty(relu.JoursDisponibles);

            relu.Completer(dossier);
            await db.SaveChangesAsync();
        }

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            MembrePersonnel complet = (await new MembrePersonnelDepot(db).TrouverAsync(ancien.Id, CancellationToken.None))!;
            Assert.Equal(dossier.Piece, complet.Piece);
            Assert.Equal(dossier.Contrat, complet.Contrat);
            Assert.Equal(dossier.EtatCivil, complet.EtatCivil);
            Assert.Equal(NiveauEtudes.Licence, complet.NiveauEtudes);
            Assert.Equal(4, complet.AnneesExperience);
            Assert.Equal(dossier.Paie, complet.Paie);
            Assert.Equal(dossier.Urgence, complet.Urgence);

            // Remplacer une paie, puis la retirer : EF doit suivre les deux.
            complet.Completer(dossier with { Paie = Paie.Creer(ModeRemuneration.Horaire, Montant.Creer(3000), null, null, null), Urgence = null });
            await db.SaveChangesAsync();
        }

        await using (ShwoDbContext db = postgres.NouveauContexte())
        {
            MembrePersonnel remplace = (await new MembrePersonnelDepot(db).TrouverAsync(ancien.Id, CancellationToken.None))!;
            Assert.Equal(Montant.Creer(3000), remplace.Paie!.Remuneration);
            Assert.Null(remplace.Paie.NumeroCnps);
            Assert.Null(remplace.Urgence);

            remplace.Completer(dossier with { Paie = null });
            await db.SaveChangesAsync();
        }

        await using ShwoDbContext lecture = postgres.NouveauContexte();
        Assert.Null((await new MembrePersonnelDepot(lecture).TrouverAsync(ancien.Id, CancellationToken.None))!.Paie);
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
