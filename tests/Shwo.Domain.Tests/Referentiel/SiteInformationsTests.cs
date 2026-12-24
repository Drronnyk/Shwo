using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Referentiel;

/// <summary>
/// Ce qu'on sait d'un site au-delà de son nom : adresse, téléphone, responsable, horaires d'ouverture jour par jour,
/// et s'il est ouvert ou fermé.
/// </summary>
public class SiteInformationsTests
{
    private static Site Akwa() => Site.Creer("Akwa", "Douala");

    private static readonly TimeOnly HuitHeures = new(8, 0);
    private static readonly TimeOnly DixHuitHeures = new(18, 0);

    // ---------- Coordonnées ----------

    [Fact]
    public void Un_nouveau_site_est_ouvert_sans_coordonnees_ni_responsable_ni_horaires()
    {
        Site site = Akwa();

        Assert.True(site.Actif);
        Assert.Null(site.Adresse);
        Assert.Null(site.Telephone);
        Assert.Null(site.ResponsableId);
        Assert.Empty(site.Horaires);
    }

    [Fact]
    public void Modifier_les_coordonnees_remplace_l_adresse_et_le_telephone_et_un_champ_vide_les_efface()
    {
        Site site = Akwa();

        site.ModifierCoordonnees("  Rue Joss, face à la pharmacie  ", Telephone.Creer("233 42 00 00"));
        Assert.Equal("Rue Joss, face à la pharmacie", site.Adresse);
        Assert.Equal(Telephone.Creer("+237233420000"), site.Telephone);

        site.ModifierCoordonnees("   ", null);
        Assert.Null(site.Adresse);
        Assert.Null(site.Telephone);
    }

    [Fact]
    public void Une_adresse_trop_longue_est_refusee_sans_rien_changer()
    {
        Site site = Akwa();
        site.ModifierCoordonnees("Rue Joss", null);

        Assert.Throws<ArgumentException>(() => site.ModifierCoordonnees(new string('a', Site.LongueurMaxAdresse + 1), null));
        Assert.Equal("Rue Joss", site.Adresse);
    }

    [Fact]
    public void Le_responsable_se_choisit_et_se_retire()
    {
        Site site = Akwa();
        Guid esther = Guid.NewGuid();

        site.DefinirResponsable(esther);
        Assert.Equal(esther, site.ResponsableId);

        site.DefinirResponsable(null);
        Assert.Null(site.ResponsableId);
    }

    [Fact]
    public void Un_site_se_place_sur_la_carte_et_s_en_retire()
    {
        Site site = Akwa();
        Assert.Null(site.Position);

        site.Localiser("CM", "Douala", PositionGeographique.Creer(4.0511m, 9.7021m));
        Assert.Equal(PositionGeographique.Creer(4.0511m, 9.7021m), site.Position);

        site.Localiser("CM", "Douala", null);
        Assert.Null(site.Position);
    }

    [Fact]
    public void Un_site_est_au_Cameroun_sauf_mention_contraire_et_peut_changer_de_pays()
    {
        Assert.Equal("CM", Akwa().Pays);

        Site site = Site.Creer("Plateau", "Dakar", " sn ");
        Assert.Equal("SN", site.Pays);

        site.Localiser("GA", "Libreville", null);
        Assert.Equal(("GA", "Libreville"), (site.Pays, site.Ville));
    }

    [Theory]
    [InlineData("", "Douala")]
    [InlineData("Cameroun", "Douala")]
    [InlineData("C1", "Douala")]
    [InlineData("GA", " ")]
    public void Une_localisation_invalide_ne_change_rien(string pays, string ville)
    {
        Site site = Akwa();
        site.Localiser("CM", "Douala", PositionGeographique.Creer(4.0511m, 9.7021m));

        Assert.Throws<ArgumentException>(() => site.Localiser(pays, ville, null));

        Assert.Equal(("CM", "Douala"), (site.Pays, site.Ville));
        Assert.NotNull(site.Position);
    }

    // ---------- Horaires ----------

    [Fact]
    public void Les_horaires_se_donnent_jour_par_jour_et_se_lisent_du_lundi_au_dimanche()
    {
        Site site = Akwa();

        site.DefinirHoraires(
        [
            HoraireOuverture.Creer(DayOfWeek.Saturday, HuitHeures, new TimeOnly(13, 0)),
            HoraireOuverture.Creer(DayOfWeek.Monday, HuitHeures, DixHuitHeures),
            HoraireOuverture.Creer(DayOfWeek.Sunday, new TimeOnly(9, 0), new TimeOnly(12, 0)),
        ]);

        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Saturday, DayOfWeek.Sunday], site.Horaires.Select(h => h.Jour));
        Assert.Equal((HuitHeures, DixHuitHeures), (site.Horaires[0].Ouverture, site.Horaires[0].Fermeture));
    }

    [Fact]
    public void Redefinir_les_horaires_remplace_les_anciens_et_une_liste_vide_les_efface()
    {
        Site site = Akwa();
        site.DefinirHoraires([HoraireOuverture.Creer(DayOfWeek.Monday, HuitHeures, DixHuitHeures)]);

        site.DefinirHoraires([HoraireOuverture.Creer(DayOfWeek.Tuesday, HuitHeures, DixHuitHeures)]);
        Assert.Equal([DayOfWeek.Tuesday], site.Horaires.Select(h => h.Jour));

        site.DefinirHoraires([]);
        Assert.Empty(site.Horaires);
    }

    [Fact]
    public void Un_jour_ne_peut_avoir_qu_un_horaire()
    {
        Site site = Akwa();
        site.DefinirHoraires([HoraireOuverture.Creer(DayOfWeek.Monday, HuitHeures, DixHuitHeures)]);

        Assert.Throws<ArgumentException>(() => site.DefinirHoraires(
        [
            HoraireOuverture.Creer(DayOfWeek.Friday, HuitHeures, DixHuitHeures),
            HoraireOuverture.Creer(DayOfWeek.Friday, new TimeOnly(14, 0), DixHuitHeures),
        ]));
        Assert.Equal([DayOfWeek.Monday], site.Horaires.Select(h => h.Jour));
    }

    [Theory]
    [InlineData(18, 0, 8, 0)]
    [InlineData(8, 0, 8, 0)]
    public void La_fermeture_doit_suivre_l_ouverture(int h1, int m1, int h2, int m2)
    {
        ArgumentException erreur = Assert.Throws<ArgumentException>(() =>
            HoraireOuverture.Creer(DayOfWeek.Monday, new TimeOnly(h1, m1), new TimeOnly(h2, m2)));

        Assert.Contains("fermeture", erreur.Message);
    }

    // ---------- Fermeture du site ----------

    [Fact]
    public void Fermer_puis_rouvrir_un_site()
    {
        Site site = Akwa();

        site.Fermer();
        Assert.False(site.Actif);

        site.Rouvrir();
        Assert.True(site.Actif);
    }
}
