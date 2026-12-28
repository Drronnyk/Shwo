using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Personnel;

public class MembrePersonnelTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Bastos = Guid.NewGuid();
    private static readonly Guid Anglais = Guid.NewGuid();
    private static readonly Guid Allemand = Guid.NewGuid();
    private static readonly Telephone Numero = Telephone.Creer("677123456");
    private static readonly DateTimeOffset Arrivee = new(2027, 5, 20, 8, 30, 0, TimeSpan.Zero);

    internal static MembrePersonnel Secretaire(string? email = null) =>
        MembrePersonnel.Creer("Ndongo", "Awa", Numero, email, RolePersonnel.Secretaire, Akwa, [], Arrivee);

    private static MembrePersonnel Enseignant(params Guid[] langues) =>
        MembrePersonnel.Creer("Fouda", "Paul", Numero, null, RolePersonnel.Enseignant, Akwa, langues, Arrivee);

    [Fact]
    public void Un_membre_est_cree_actif_avec_ses_informations_et_sa_date_d_arrivee()
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            " Ndongo ", " Awa ", Numero, " Awa.Ndongo@Shwo.CM ", RolePersonnel.Secretaire, Akwa, [], Arrivee);

        Assert.Equal("Ndongo", membre.Nom);
        Assert.Equal("Awa", membre.Prenom);
        Assert.Equal(Numero, membre.Telephone);
        Assert.Equal("awa.ndongo@shwo.cm", membre.Email);
        Assert.Equal(RolePersonnel.Secretaire, membre.Role);
        Assert.Equal(Akwa, membre.SiteId);
        Assert.Empty(membre.LanguesEnseignees);
        Assert.Equal(Arrivee, membre.ArriveLe);
        Assert.True(membre.Actif);
    }

    [Fact]
    public void Un_enseignant_garde_ses_langues_sans_doublon()
    {
        MembrePersonnel membre = Enseignant(Anglais, Allemand, Anglais);

        Assert.Equal([Anglais, Allemand], membre.LanguesEnseignees);
    }

    [Fact]
    public void Un_enseignant_enseigne_au_moins_une_langue()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Enseignant());

        Assert.Contains("langue", exception.Message);
    }

    [Fact]
    public void Seul_un_enseignant_a_des_langues_enseignees()
    {
        MembrePersonnel membre = MembrePersonnel.Creer(
            "Ndongo", "Awa", Numero, null, RolePersonnel.Secretaire, Akwa, [Anglais], Arrivee);

        Assert.Empty(membre.LanguesEnseignees);
    }

    [Fact]
    public void Une_secretaire_ou_un_enseignant_travaille_dans_un_site()
    {
        Assert.Throws<ArgumentException>(
            () => MembrePersonnel.Creer("Ndongo", "Awa", Numero, null, RolePersonnel.Secretaire, null, [], Arrivee));
        Assert.Throws<ArgumentException>(
            () => MembrePersonnel.Creer("Fouda", "Paul", Numero, null, RolePersonnel.Enseignant, Guid.Empty, [Anglais], Arrivee));
    }

    [Fact]
    public void Un_directeur_n_a_pas_de_site_il_les_voit_tous()
    {
        MembrePersonnel directeur = MembrePersonnel.Creer(
            "Mballa", "Jean", Numero, null, RolePersonnel.Directeur, Akwa, [], Arrivee);

        Assert.Null(directeur.SiteId);
    }

    [Fact]
    public void Les_saisies_invalides_sont_refusees()
    {
        Assert.Throws<ArgumentException>(
            () => MembrePersonnel.Creer(" ", "Awa", Numero, null, RolePersonnel.Secretaire, Akwa, [], Arrivee));
        Assert.Throws<ArgumentException>(
            () => MembrePersonnel.Creer("Ndongo", "Awa", Numero, "pas-un-email", RolePersonnel.Secretaire, Akwa, [], Arrivee));
        Assert.Throws<ArgumentException>(
            () => MembrePersonnel.Creer("Ndongo", "Awa", Numero, null, (RolePersonnel)9, Akwa, [], Arrivee));
        Assert.Throws<ArgumentNullException>(
            () => MembrePersonnel.Creer("Ndongo", "Awa", null!, null, RolePersonnel.Secretaire, Akwa, [], Arrivee));
    }

    [Fact]
    public void Modifier_corrige_les_coordonnees_et_les_langues_d_un_enseignant()
    {
        MembrePersonnel membre = Enseignant(Anglais);
        Telephone nouveau = Telephone.Creer("+33 6 12 34 56 78");

        membre.Modifier("Fouda Ateba", "Paul", nouveau, "paul@shwo.cm", [Allemand]);

        Assert.Equal("Fouda Ateba", membre.Nom);
        Assert.Equal(nouveau, membre.Telephone);
        Assert.Equal("paul@shwo.cm", membre.Email);
        Assert.Equal([Allemand], membre.LanguesEnseignees);
    }

    [Fact]
    public void Une_modification_invalide_ne_change_rien()
    {
        MembrePersonnel membre = Enseignant(Anglais);

        Assert.Throws<ArgumentException>(() => membre.Modifier("Fouda", "Paul", Numero, null, []));
        Assert.Throws<ArgumentException>(() => membre.Modifier("", "Paul", Numero, null, [Allemand]));

        Assert.Equal("Fouda", membre.Nom);
        Assert.Equal([Anglais], membre.LanguesEnseignees);
    }

    [Fact]
    public void Changer_le_nom_verifie_les_deux_avant_de_changer()
    {
        MembrePersonnel membre = Secretaire();
        membre.ChangerNom(" Gina ", "Vega");

        Assert.Throws<ArgumentException>(() => membre.ChangerNom("Paul", " "));
        Assert.Throws<ArgumentException>(() => membre.ChangerNom("", "Fouda"));

        Assert.Equal(("Gina", "Vega"), (membre.Prenom, membre.Nom));
    }

    [Fact]
    public void Changer_de_role_change_le_site_et_les_langues_selon_le_nouveau_role()
    {
        MembrePersonnel membre = Secretaire();

        membre.ChangerDeRole(RolePersonnel.Enseignant, Bastos, [Anglais]);
        Assert.Equal(RolePersonnel.Enseignant, membre.Role);
        Assert.Equal(Bastos, membre.SiteId);
        Assert.Equal([Anglais], membre.LanguesEnseignees);

        membre.ChangerDeRole(RolePersonnel.Directeur, Bastos, [Anglais]);
        Assert.Null(membre.SiteId);
        Assert.Empty(membre.LanguesEnseignees);
    }

    [Fact]
    public void Un_changement_de_role_invalide_ne_change_rien()
    {
        MembrePersonnel membre = Secretaire();

        Assert.Throws<ArgumentException>(() => membre.ChangerDeRole(RolePersonnel.Enseignant, Bastos, []));

        Assert.Equal(RolePersonnel.Secretaire, membre.Role);
        Assert.Equal(Akwa, membre.SiteId);
    }

    [Fact]
    public void Un_membre_desactive_peut_etre_reactive()
    {
        MembrePersonnel membre = Secretaire();

        membre.Desactiver();
        Assert.False(membre.Actif);
        Assert.Throws<InvalidOperationException>(() => membre.Desactiver());

        membre.Reactiver();
        Assert.True(membre.Actif);
        Assert.Throws<InvalidOperationException>(() => membre.Reactiver());
    }

    [Fact]
    public void Un_membre_desactive_ne_peut_etre_ni_modifie_ni_change_de_role()
    {
        MembrePersonnel membre = Secretaire();
        membre.Desactiver();

        Assert.Throws<InvalidOperationException>(() => membre.Modifier("Ndongo", "Awa", Numero, null, []));
        Assert.Throws<InvalidOperationException>(() => membre.ChangerDeRole(RolePersonnel.Directeur, null, []));
    }
}

public class NiveauxEnseignesTests
{
    private static readonly Guid Akwa = Guid.NewGuid();
    private static readonly Guid Anglais = Guid.NewGuid();
    private static readonly Guid Allemand = Guid.NewGuid();

    private static MembrePersonnel Enseignant(params Guid[] langues) => MembrePersonnel.Creer(
        "Fouda", "Paul", Telephone.Creer("677123456"), null, RolePersonnel.Enseignant, Akwa, langues,
        new DateTimeOffset(2027, 5, 20, 8, 30, 0, TimeSpan.Zero));

    [Fact]
    public void Sans_precision_un_enseignant_prend_tous_les_niveaux()
    {
        Assert.Empty(Enseignant(Anglais).NiveauxPour(Anglais));
    }

    [Fact]
    public void Le_directeur_precise_les_niveaux_langue_par_langue()
    {
        MembrePersonnel paul = Enseignant(Anglais, Allemand);

        paul.DefinirNiveaux(Anglais, [Niveau.B2, Niveau.B1, Niveau.B1]);
        paul.DefinirNiveaux(Allemand, [Niveau.A1]);
        paul.DefinirNiveaux(Anglais, [Niveau.C1, Niveau.B2]);

        Assert.Equal([Niveau.B2, Niveau.C1], paul.NiveauxPour(Anglais));
        Assert.Equal([Niveau.A1], paul.NiveauxPour(Allemand));
    }

    [Fact]
    public void Preciser_les_niveaux_d_une_langue_non_enseignee_est_refuse()
    {
        Assert.Throws<InvalidOperationException>(() => Enseignant(Anglais).DefinirNiveaux(Allemand, [Niveau.A1]));
    }

    [Fact]
    public void Les_niveaux_d_une_langue_retiree_disparaissent_avec_elle()
    {
        MembrePersonnel paul = Enseignant(Anglais, Allemand);
        paul.DefinirNiveaux(Allemand, [Niveau.A1]);

        paul.Modifier("Fouda", "Paul", paul.Telephone, null, [Anglais]);

        Assert.Empty(paul.NiveauxEnseignes);
    }

    [Fact]
    public void L_adresse_de_l_invitation_remplace_celle_de_la_fiche_en_minuscules()
    {
        MembrePersonnel awa = MembrePersonnelTests.Secretaire("awa@shwo.cm");

        awa.ChangerEmail(" Awa.Ndongo@Gmail.com ");

        Assert.Equal("awa.ndongo@gmail.com", awa.Email);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("pas-une-adresse")]
    public void Une_invitation_exige_une_adresse_valide(string email)
    {
        MembrePersonnel awa = MembrePersonnelTests.Secretaire("awa@shwo.cm");

        Assert.Throws<ArgumentException>(() => awa.ChangerEmail(email));
        Assert.Equal("awa@shwo.cm", awa.Email);
    }

    [Fact]
    public void On_ne_change_pas_l_adresse_d_un_membre_desactive()
    {
        MembrePersonnel awa = MembrePersonnelTests.Secretaire("awa@shwo.cm");
        awa.Desactiver();

        Assert.Throws<InvalidOperationException>(() => awa.ChangerEmail("awa@gmail.com"));
    }
}
