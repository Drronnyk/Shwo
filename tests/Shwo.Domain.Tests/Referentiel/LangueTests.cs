using Shwo.Domain.ValueObjects;
using Shwo.Domain.Referentiel;

namespace Shwo.Domain.Tests.Referentiel;

public class LangueTests
{
    [Fact]
    public void Une_langue_est_creee_avec_son_nom_et_son_code()
    {
        Langue langue = Langue.Creer("Anglais", "en");

        Assert.Equal("Anglais", langue.Nom);
        Assert.Equal("en", langue.Code);
    }

    [Theory]
    [InlineData("EN")]
    [InlineData(" En ")]
    public void Le_code_est_converti_en_minuscules(string code)
    {
        Langue langue = Langue.Creer("Anglais", code);

        Assert.Equal("en", langue.Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("e")]
    [InlineData("eng")]
    [InlineData("e1")]
    [InlineData("é n")]
    public void Un_code_qui_n_a_pas_exactement_deux_lettres_est_refuse(string? code)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Langue.Creer("Anglais", code!));

        Assert.Contains("2 lettres", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Une_langue_sans_nom_est_refusee(string? nom)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Langue.Creer(nom!, "en"));

        Assert.Contains("nom de la langue", exception.Message);
    }

    [Fact]
    public void Un_nom_de_langue_trop_long_est_refuse()
    {
        string nomTropLong = new('a', Langue.LongueurMaxNom + 1);

        Assert.Throws<ArgumentException>(() => Langue.Creer(nomTropLong, "en"));
    }

    [Fact]
    public void Renommer_une_langue_change_son_nom_mais_pas_son_code()
    {
        Langue langue = Langue.Creer("Anglais", "en");

        langue.Renommer("  English ");

        Assert.Equal("English", langue.Nom);
        Assert.Equal("en", langue.Code);
    }

    [Fact]
    public void Renommer_une_langue_avec_un_nom_vide_est_refuse_et_garde_l_ancien_nom()
    {
        Langue langue = Langue.Creer("Anglais", "en");

        Assert.Throws<ArgumentException>(() => langue.Renommer(" "));
        Assert.Equal("Anglais", langue.Nom);
    }
}

public class LangueParametrageTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();

    private static Langue Anglais() => Langue.Creer("Anglais", "en");

    [Fact]
    public void Une_nouvelle_langue_a_un_drapeau_une_couleur_et_pas_de_frais_par_defaut()
    {
        Langue langue = Anglais();

        Assert.Equal("gb", langue.Drapeau);
        Assert.Equal(Langue.CouleurParDefaut, langue.Couleur);
        Assert.Null(langue.Description);
        Assert.Equal(Montant.Zero, langue.FraisInscription);
        Assert.Empty(langue.Niveaux);
        Assert.Empty(langue.SitesActifs);
    }

    [Fact]
    public void Le_drapeau_par_defaut_est_celui_du_code_quand_aucun_pays_n_est_connu()
    {
        Assert.Equal("de", Langue.Creer("Allemand", "de").Drapeau);
    }

    [Fact]
    public void Une_langue_est_creee_avec_toutes_ses_informations()
    {
        Langue langue = Langue.Creer("Anglais", "en", "US", "#1D4ED8", "  Anglais général et des affaires ", Montant.Creer(15_000m));

        Assert.Equal("us", langue.Drapeau);
        Assert.Equal("#1d4ed8", langue.Couleur);
        Assert.Equal("Anglais général et des affaires", langue.Description);
        Assert.Equal(Montant.Creer(15_000m), langue.FraisInscription);
    }

    [Theory]
    [InlineData("bleu")]
    [InlineData("#12345")]
    [InlineData("#12345G")]
    public void Une_couleur_qui_n_est_pas_hexadecimale_est_refusee(string couleur)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Langue.Creer("Anglais", "en", null, couleur, null));

        Assert.Contains("couleur", exception.Message);
    }

    [Theory]
    [InlineData("g")]
    [InlineData("gbr")]
    [InlineData("g1")]
    public void Un_drapeau_qui_n_est_pas_un_code_pays_est_refuse(string drapeau)
    {
        Assert.Throws<ArgumentException>(() => Langue.Creer("Anglais", "en", drapeau, null, null));
    }

    [Fact]
    public void Des_frais_d_inscription_absents_sont_refuses_a_la_modification()
    {
        Langue langue = Anglais();

        Assert.Throws<ArgumentNullException>(() => langue.Modifier("Anglais", null, null, null, null!));
        Assert.Equal(Montant.Zero, langue.FraisInscription);
    }

    [Fact]
    public void Une_description_vide_vaut_pas_de_description()
    {
        Assert.Null(Langue.Creer("Anglais", "en", null, null, "   ").Description);
    }

    [Fact]
    public void Modifier_change_les_informations_sauf_le_code()
    {
        Langue langue = Anglais();

        langue.Modifier("English", "us", "#0f766e", "Cours du soir", Montant.Creer(20_000m));

        Assert.Equal("English", langue.Nom);
        Assert.Equal("en", langue.Code);
        Assert.Equal("us", langue.Drapeau);
        Assert.Equal("#0f766e", langue.Couleur);
        Assert.Equal("Cours du soir", langue.Description);
        Assert.Equal(Montant.Creer(20_000m), langue.FraisInscription);
    }

    [Fact]
    public void Une_modification_invalide_ne_change_rien()
    {
        Langue langue = Anglais();

        Assert.Throws<ArgumentException>(() => langue.Modifier("English", "us", "rouge", null, Montant.Zero));

        Assert.Equal("Anglais", langue.Nom);
        Assert.Equal("gb", langue.Drapeau);
    }

    [Fact]
    public void Les_niveaux_sont_ranges_dans_l_ordre_du_CECRL_avec_leur_duree()
    {
        Langue langue = Anglais();

        langue.DefinirNiveaux([(Niveau.B1, 16), (Niveau.A1, 12), (Niveau.A2, 12)]);

        Assert.Equal([Niveau.A1, Niveau.A2, Niveau.B1], langue.Niveaux.Select(n => n.Niveau));
        Assert.Equal(16, langue.DureeEnSemaines(Niveau.B1));
        Assert.True(langue.Propose(Niveau.A2));
        Assert.False(langue.Propose(Niveau.C1));
        Assert.Null(langue.DureeEnSemaines(Niveau.C1));
    }

    [Fact]
    public void Un_niveau_garde_sa_description_nettoyee_et_un_texte_vide_vaut_aucune()
    {
        Langue langue = Anglais();

        langue.DefinirNiveaux([(Niveau.A1, 12, "  Se présenter.  "), (Niveau.A2, 12, "   ")]);

        Assert.Equal("Se présenter.", langue.Niveaux[0].Description);
        Assert.Null(langue.Niveaux[1].Description);
    }

    [Fact]
    public void Une_description_de_niveau_trop_longue_est_refusee_sans_toucher_aux_niveaux()
    {
        Langue langue = Anglais();
        langue.DefinirNiveaux([(Niveau.A1, 12)]);
        string longue = new('a', NiveauLangue.LongueurMaxDescription + 1);

        Assert.Throws<ArgumentException>(() => langue.DefinirNiveaux([(Niveau.B1, 12, longue)]));

        Assert.Equal(Niveau.A1, Assert.Single(langue.Niveaux).Niveau);
    }

    [Fact]
    public void Redefinir_les_niveaux_remplace_les_anciens()
    {
        Langue langue = Anglais();
        langue.DefinirNiveaux([(Niveau.A1, 12), (Niveau.A2, 12)]);

        langue.DefinirNiveaux([(Niveau.C2, 20)]);

        NiveauLangue seul = Assert.Single(langue.Niveaux);
        Assert.Equal(Niveau.C2, seul.Niveau);
        Assert.Equal(20, seul.DureeSemaines);
    }

    [Fact]
    public void Un_niveau_en_double_est_refuse()
    {
        Langue langue = Anglais();

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => langue.DefinirNiveaux([(Niveau.A1, 12), (Niveau.A1, 10)]));

        Assert.Contains("A1", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(NiveauLangue.MaxSemaines + 1)]
    public void Une_duree_hors_limites_est_refusee_et_ne_change_rien(int semaines)
    {
        Langue langue = Anglais();
        langue.DefinirNiveaux([(Niveau.A1, 12)]);

        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => langue.DefinirNiveaux([(Niveau.A2, semaines)]));

        Assert.Contains("semaines", exception.Message);
        Assert.Equal(Niveau.A1, Assert.Single(langue.Niveaux).Niveau);
    }

    [Fact]
    public void Un_niveau_inconnu_est_refuse()
    {
        Assert.Throws<ArgumentException>(() => Anglais().DefinirNiveaux([((Niveau)42, 12)]));
    }

    [Fact]
    public void Une_langue_s_active_et_se_desactive_site_par_site()
    {
        Langue langue = Anglais();

        langue.ActiverSur(Akwa);
        langue.ActiverSur(Akwa);
        langue.ActiverSur(Bastos);
        langue.DesactiverSur(Bastos);

        Assert.Equal([Akwa], langue.SitesActifs);
        Assert.True(langue.EstActiveSur(Akwa));
        Assert.False(langue.EstActiveSur(Bastos));
    }

    [Fact]
    public void Activer_sans_site_est_refuse()
    {
        Assert.Throws<ArgumentException>(() => Anglais().ActiverSur(Guid.Empty));
    }
}
