using Shwo.Domain.Apprenants;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Tests.Apprenants;

public class ApprenantTests
{
    private static readonly Guid SiteDouala = Guid.NewGuid();
    private static readonly Telephone Numero = Telephone.Creer("677123456");

    private static Apprenant CreerApprenant(string? email = null) =>
        Apprenant.Creer("Mbarga", "Aïcha", Numero, email, LangueInterface.Francais, SiteDouala);

    [Fact]
    public void Un_apprenant_est_cree_avec_ses_informations()
    {
        Apprenant apprenant = Apprenant.Creer(" Mbarga ", " Aïcha ", Numero, null, LangueInterface.Anglais, SiteDouala);

        Assert.Equal("Mbarga", apprenant.Nom);
        Assert.Equal("Aïcha", apprenant.Prenom);
        Assert.Equal(Numero, apprenant.Telephone);
        Assert.Null(apprenant.Email);
        Assert.Equal(LangueInterface.Anglais, apprenant.LangueInterface);
        Assert.Equal(SiteDouala, apprenant.SiteId);
    }

    [Fact]
    public void L_email_est_facultatif_et_une_chaine_vide_vaut_absence_d_email()
    {
        Assert.Null(CreerApprenant(email: "   ").Email);
    }

    [Fact]
    public void L_email_est_normalise_en_minuscules()
    {
        Assert.Equal("aicha.mbarga@exemple.cm", CreerApprenant(email: " Aicha.Mbarga@Exemple.CM ").Email);
    }

    [Theory]
    [InlineData("aicha")]
    [InlineData("aicha@")]
    [InlineData("aicha@exemple")]
    [InlineData("Aïcha <aicha@exemple.cm>")]
    public void Un_email_invalide_est_refuse(string email)
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(() => CreerApprenant(email));

        Assert.Contains("email", exception.Message);
    }

    [Fact]
    public void Un_apprenant_sans_nom_ou_sans_prenom_est_refuse()
    {
        Assert.Throws<ArgumentException>(
            () => Apprenant.Creer(" ", "Aïcha", Numero, null, LangueInterface.Francais, SiteDouala));
        Assert.Throws<ArgumentException>(
            () => Apprenant.Creer("Mbarga", "", Numero, null, LangueInterface.Francais, SiteDouala));
    }

    [Fact]
    public void Un_apprenant_sans_telephone_est_refuse()
    {
        Assert.Throws<ArgumentNullException>(
            () => Apprenant.Creer("Mbarga", "Aïcha", null!, null, LangueInterface.Francais, SiteDouala));
    }

    [Fact]
    public void Un_apprenant_sans_site_est_refuse()
    {
        ArgumentException exception = Assert.Throws<ArgumentException>(
            () => Apprenant.Creer("Mbarga", "Aïcha", Numero, null, LangueInterface.Francais, Guid.Empty));

        Assert.Contains("site", exception.Message);
    }

    [Fact]
    public void Une_langue_d_interface_inconnue_est_refusee()
    {
        Assert.Throws<ArgumentException>(
            () => Apprenant.Creer("Mbarga", "Aïcha", Numero, null, (LangueInterface)9, SiteDouala));
    }

    [Fact]
    public void Modifier_les_coordonnees_change_le_telephone_et_l_email()
    {
        Apprenant apprenant = CreerApprenant();
        Telephone nouveauNumero = Telephone.Creer("699 00 11 22");

        apprenant.ModifierCoordonnees(nouveauNumero, "aicha@exemple.cm");

        Assert.Equal(nouveauNumero, apprenant.Telephone);
        Assert.Equal("aicha@exemple.cm", apprenant.Email);
    }

    [Fact]
    public void Une_modification_avec_un_email_invalide_ne_change_rien()
    {
        Apprenant apprenant = CreerApprenant(email: "aicha@exemple.cm");

        Assert.Throws<ArgumentException>(
            () => apprenant.ModifierCoordonnees(Telephone.Creer("699001122"), "invalide"));

        Assert.Equal(Numero, apprenant.Telephone);
        Assert.Equal("aicha@exemple.cm", apprenant.Email);
    }

    [Fact]
    public void Changer_de_site_met_a_jour_le_site()
    {
        Apprenant apprenant = CreerApprenant();
        Guid siteYaounde = Guid.NewGuid();

        apprenant.ChangerDeSite(siteYaounde);

        Assert.Equal(siteYaounde, apprenant.SiteId);
    }
}
