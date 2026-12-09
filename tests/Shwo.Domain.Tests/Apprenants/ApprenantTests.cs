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
    public void Modifier_change_tous_les_champs_de_la_fiche()
    {
        Apprenant apprenant = CreerApprenant();
        Telephone nouveauNumero = Telephone.Creer("699 00 11 22");

        apprenant.Modifier(" Mbarga Ndzi ", " Aïcha Laure ", nouveauNumero, " Aicha@Exemple.CM ", LangueInterface.Anglais);

        Assert.Equal("Mbarga Ndzi", apprenant.Nom);
        Assert.Equal("Aïcha Laure", apprenant.Prenom);
        Assert.Equal(nouveauNumero, apprenant.Telephone);
        Assert.Equal("aicha@exemple.cm", apprenant.Email);
        Assert.Equal(LangueInterface.Anglais, apprenant.LangueInterface);
        Assert.Equal(SiteDouala, apprenant.SiteId);
    }

    [Fact]
    public void Une_modification_invalide_ne_change_rien()
    {
        Apprenant apprenant = CreerApprenant(email: "aicha@exemple.cm");

        Assert.Throws<ArgumentException>(
            () => apprenant.Modifier("Ndzi", "Laure", Telephone.Creer("699001122"), "invalide", LangueInterface.Anglais));
        Assert.Throws<ArgumentException>(
            () => apprenant.Modifier("Ndzi", " ", Telephone.Creer("699001122"), null, LangueInterface.Anglais));
        Assert.Throws<ArgumentException>(
            () => apprenant.Modifier("Ndzi", "Laure", Telephone.Creer("699001122"), null, (LangueInterface)9));

        Assert.Equal("Mbarga", apprenant.Nom);
        Assert.Equal("Aïcha", apprenant.Prenom);
        Assert.Equal(Numero, apprenant.Telephone);
        Assert.Equal("aicha@exemple.cm", apprenant.Email);
        Assert.Equal(LangueInterface.Francais, apprenant.LangueInterface);
    }

    [Fact]
    public void Un_nouvel_apprenant_n_est_pas_archive()
    {
        Apprenant apprenant = CreerApprenant();

        Assert.False(apprenant.EstArchive);
        Assert.Null(apprenant.ArchiveLe);
    }

    [Fact]
    public void Archiver_garde_la_date_de_l_archivage()
    {
        Apprenant apprenant = CreerApprenant();
        DateTimeOffset maintenant = new(2027, 5, 20, 9, 0, 0, TimeSpan.Zero);

        apprenant.Archiver(maintenant);

        Assert.True(apprenant.EstArchive);
        Assert.Equal(maintenant, apprenant.ArchiveLe);
    }

    [Fact]
    public void Un_apprenant_archive_ne_peut_etre_ni_archive_a_nouveau_ni_modifie()
    {
        Apprenant apprenant = CreerApprenant();
        apprenant.Archiver(DateTimeOffset.UtcNow);

        Assert.Throws<InvalidOperationException>(() => apprenant.Archiver(DateTimeOffset.UtcNow));
        Assert.Throws<InvalidOperationException>(
            () => apprenant.Modifier("Ndzi", "Laure", Numero, null, LangueInterface.Francais));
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
