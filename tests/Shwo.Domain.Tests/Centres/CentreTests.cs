using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Centres;

public class CentreTests
{
    private static readonly DateTimeOffset Ouverture = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);

    private static Centre BingDeutsch() => Centre.Creer("BingDeutsch", Ouverture);

    [Fact]
    public void Un_centre_est_cree_actif_avec_son_nom_et_sa_date_d_ouverture()
    {
        Centre centre = Centre.Creer("  BingDeutsch  ", Ouverture);

        Assert.Equal("BingDeutsch", centre.Nom);
        Assert.Equal(Ouverture, centre.CreeLe);
        Assert.True(centre.Actif);
    }

    [Fact]
    public void Un_nouveau_centre_n_a_encore_aucune_coordonnee()
    {
        Centre centre = BingDeutsch();

        Assert.Null(centre.Adresse);
        Assert.Null(centre.Telephone);
        Assert.Null(centre.Email);
        Assert.Null(centre.MentionsRecu);
    }

    [Fact]
    public void Un_centre_imprime_des_recus_classiques_jusqu_a_ce_qu_il_choisisse_un_autre_style()
    {
        Centre centre = BingDeutsch();
        Assert.Equal(StyleRecu.FactureA5, centre.StyleRecu);

        centre.ChoisirStyleRecu(StyleRecu.Compact);
        Assert.Equal(StyleRecu.Compact, centre.StyleRecu);

        Assert.Throws<ArgumentException>(() => centre.ChoisirStyleRecu((StyleRecu)99));
    }

    // ---------- Mentions légales ----------

    [Fact]
    public void Les_numeros_officiels_sont_nettoyes_et_un_champ_vide_efface_l_ancien()
    {
        Centre centre = BingDeutsch();

        centre.ModifierMentionsLegales(" 123/MINEFOP ", " M012345678901A ");
        Assert.Equal(("123/MINEFOP", "M012345678901A"), (centre.NumeroAgrement, centre.NumeroContribuable));

        centre.ModifierMentionsLegales("  ", "M012345678901A");
        Assert.Null(centre.NumeroAgrement);
    }

    [Fact]
    public void Un_numero_trop_long_est_refuse_sans_rien_changer()
    {
        Centre centre = BingDeutsch();

        Assert.Throws<ArgumentException>(
            () => centre.ModifierMentionsLegales("123", new string('9', Centre.LongueurMaxNumeroOfficiel + 1)));
        Assert.Null(centre.NumeroAgrement);
    }

    // ---------- Moyens de paiement ----------

    [Fact]
    public void Un_nouveau_centre_accepte_tous_les_moyens_de_paiement()
    {
        Assert.Equal(Enum.GetValues<ModePaiement>(), BingDeutsch().ModesPaiement);
    }

    [Fact]
    public void Le_centre_garde_les_moyens_choisis_sans_doublon_et_toujours_dans_le_meme_ordre()
    {
        Centre centre = BingDeutsch();

        centre.ChoisirModesPaiement([ModePaiement.VirementBancaire, ModePaiement.Especes, ModePaiement.Especes]);

        Assert.Equal([ModePaiement.Especes, ModePaiement.VirementBancaire], centre.ModesPaiement);
        Assert.True(centre.Accepte(ModePaiement.VirementBancaire));
        Assert.False(centre.Accepte(ModePaiement.OrangeMoney));
    }

    [Fact]
    public void Le_message_de_relance_se_remplace_et_un_texte_vide_revient_a_celui_de_Shwo()
    {
        Centre centre = BingDeutsch();

        centre.ModifierMessageRelance(" Bonjour {prénom} ");
        Assert.Equal("Bonjour {prénom}", centre.MessageRelance);
        Assert.Throws<ArgumentException>(() => centre.ModifierMessageRelance(new string('a', Centre.LongueurMaxMessageRelance + 1)));

        centre.ModifierMessageRelance("  ");
        Assert.Null(centre.MessageRelance);
    }

    [Fact]
    public void Un_centre_garde_au_moins_un_moyen_de_paiement()
    {
        Centre centre = BingDeutsch();

        Assert.Throws<ArgumentException>(() => centre.ChoisirModesPaiement([]));
        Assert.Throws<ArgumentException>(() => centre.ChoisirModesPaiement([(ModePaiement)99]));
        Assert.Equal(4, centre.ModesPaiement.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Un_centre_sans_nom_est_refuse(string? nom)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => Centre.Creer(nom!, Ouverture));

        Assert.Contains("nom du centre", exception.Message);
    }

    [Fact]
    public void Un_nom_de_centre_trop_long_est_refuse()
    {
        string nom = new('a', Centre.LongueurMaxNom + 1);

        ArgumentException exception = Assert.Throws<ArgumentException>(() => Centre.Creer(nom, Ouverture));

        Assert.Contains($"{Centre.LongueurMaxNom} caractères", exception.Message);
    }

    [Fact]
    public void Modifier_les_informations_remplace_le_nom_et_les_coordonnees_des_recus()
    {
        Centre centre = BingDeutsch();
        Telephone telephone = Telephone.Creer("677123456");

        centre.ModifierInformations(
            " BingDeutsch Douala ", " Rue Joss, Akwa ", telephone, " Contact@BingDeutsch.CM ", " Les frais ne sont pas remboursés. ");

        Assert.Equal("BingDeutsch Douala", centre.Nom);
        Assert.Equal("Rue Joss, Akwa", centre.Adresse);
        Assert.Equal(telephone, centre.Telephone);
        Assert.Equal("contact@bingdeutsch.cm", centre.Email);
        Assert.Equal("Les frais ne sont pas remboursés.", centre.MentionsRecu);
    }

    [Fact]
    public void Des_coordonnees_vides_effacent_les_anciennes()
    {
        Centre centre = BingDeutsch();
        centre.ModifierInformations("BingDeutsch", "Rue Joss", Telephone.Creer("677123456"), "contact@bingdeutsch.cm", "Merci");

        centre.ModifierInformations("BingDeutsch", "  ", null, "", null);

        Assert.Null(centre.Adresse);
        Assert.Null(centre.Telephone);
        Assert.Null(centre.Email);
        Assert.Null(centre.MentionsRecu);
    }

    [Fact]
    public void Une_modification_invalide_ne_change_rien()
    {
        Centre centre = BingDeutsch();
        centre.ModifierInformations("BingDeutsch", "Rue Joss", null, "contact@bingdeutsch.cm", null);

        Assert.Throws<ArgumentException>(() =>
            centre.ModifierInformations("Nouveau nom", "Autre rue", null, "pas-un-email", null));

        Assert.Equal("BingDeutsch", centre.Nom);
        Assert.Equal("Rue Joss", centre.Adresse);
        Assert.Equal("contact@bingdeutsch.cm", centre.Email);
    }

    [Fact]
    public void Des_mentions_de_recu_trop_longues_sont_refusees()
    {
        Centre centre = BingDeutsch();
        string mentions = new('a', Centre.LongueurMaxMentionsRecu + 1);

        ArgumentException exception = Assert.Throws<ArgumentException>(() =>
            centre.ModifierInformations("BingDeutsch", null, null, null, mentions));

        Assert.Contains("mentions", exception.Message);
    }

    [Fact]
    public void Suspendre_un_centre_le_rend_inactif_et_le_reactiver_le_rouvre()
    {
        Centre centre = BingDeutsch();

        centre.Suspendre();
        Assert.False(centre.Actif);

        centre.Reactiver();
        Assert.True(centre.Actif);
    }

    [Fact]
    public void Suspendre_deux_fois_reste_sans_effet()
    {
        Centre centre = BingDeutsch();

        centre.Suspendre();
        centre.Suspendre();

        Assert.False(centre.Actif);
    }
}

public class CentreLogoTests
{
    private static readonly DateTimeOffset Ouverture = new(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Import = new(2026, 12, 16, 16, 30, 0, TimeSpan.Zero);

    [Fact]
    public void Un_nouveau_centre_n_a_pas_de_logo()
    {
        Centre centre = Centre.Creer("BingDeutsch", Ouverture);

        Assert.Null(centre.Logo);
        Assert.Null(centre.LogoModifieLe);
    }

    [Fact]
    public void Definir_un_logo_le_garde_avec_sa_date()
    {
        Centre centre = Centre.Creer("BingDeutsch", Ouverture);
        Logo logo = Logo.Creer(LogoTests.Png);

        centre.DefinirLogo(logo, Import);

        Assert.Same(logo, centre.Logo);
        Assert.Equal(Import, centre.LogoModifieLe);
    }

    [Fact]
    public void Retirer_le_logo_revient_au_logo_de_Shwo()
    {
        Centre centre = Centre.Creer("BingDeutsch", Ouverture);
        centre.DefinirLogo(Logo.Creer(LogoTests.Png), Import);

        centre.RetirerLogo();

        Assert.Null(centre.Logo);
        Assert.Null(centre.LogoModifieLe);
    }

    [Fact]
    public void Les_e_mails_se_comptent_par_mois()
    {
        Centre centre = Centre.Creer("Goethe Douala", DateTimeOffset.UnixEpoch);
        Assert.Equal(0, centre.EmailsEnvoyesEn(new DateOnly(2027, 5, 1)));

        centre.CompterEmail(new DateOnly(2027, 5, 3));
        centre.CompterEmail(new DateOnly(2027, 5, 31));
        Assert.Equal(2, centre.EmailsEnvoyesEn(new DateOnly(2027, 5, 10)));
        Assert.Equal(0, centre.EmailsEnvoyesEn(new DateOnly(2027, 6, 1)));

        centre.CompterEmail(new DateOnly(2027, 6, 1));
        Assert.Equal(1, centre.EmailsEnvoyesEn(new DateOnly(2027, 6, 1)));
    }
}
