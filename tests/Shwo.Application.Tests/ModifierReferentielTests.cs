using Shwo.Application.Common;
using Shwo.Application.Referentiel;
using Shwo.Application.Sites;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

/// <summary>J12 : le directeur corrige le référentiel (US-01 à US-03).</summary>
public class ModifierReferentielTests
{
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    // --- Sites ---

    [Fact]
    public async Task Un_site_est_modifie_et_sauvegarde()
    {
        Site site = Site.Creer("Douala Akwa", "Douala");
        _sites.Ajouter(site);

        Resultat<SiteDto> resultat = await new ModifierSite(_sites, new FauxMembrePersonnelDepot(), _uniteDeTravail)
            .ExecuterAsync(new ModifierSiteCommande(site.Id, "Douala Bonapriso", "Douala"));

        Assert.True(resultat.EstSucces);
        Assert.Equal("Douala Bonapriso", resultat.Valeur!.Nom);
        Assert.Equal("Douala Bonapriso", site.Nom);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_site_peut_garder_son_nom_en_changeant_de_casse()
    {
        Site site = Site.Creer("Douala akwa", "Douala");
        _sites.Ajouter(site);

        Resultat<SiteDto> resultat = await new ModifierSite(_sites, new FauxMembrePersonnelDepot(), _uniteDeTravail)
            .ExecuterAsync(new ModifierSiteCommande(site.Id, "Douala Akwa", "Douala"));

        Assert.True(resultat.EstSucces);
        Assert.Equal("Douala Akwa", site.Nom);
    }

    [Fact]
    public async Task Un_site_ne_peut_pas_prendre_le_nom_d_un_autre_site()
    {
        Site akwa = Site.Creer("Douala Akwa", "Douala");
        _sites.Ajouter(akwa);
        _sites.Ajouter(Site.Creer("Yaoundé Bastos", "Yaoundé"));

        Resultat<SiteDto> resultat = await new ModifierSite(_sites, new FauxMembrePersonnelDepot(), _uniteDeTravail)
            .ExecuterAsync(new ModifierSiteCommande(akwa.Id, " yaoundé bastos ", "Yaoundé"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal("Douala Akwa", akwa.Nom);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Modifier_un_site_inconnu_renvoie_introuvable()
    {
        Resultat<SiteDto> resultat = await new ModifierSite(_sites, new FauxMembrePersonnelDepot(), _uniteDeTravail)
            .ExecuterAsync(new ModifierSiteCommande(Guid.NewGuid(), "Douala Akwa", "Douala"));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    // --- Langues ---

    [Fact]
    public async Task Une_langue_est_modifiee_sans_changer_son_code()
    {
        Langue langue = Langue.Creer("Anglais", "en");
        _langues.Ajouter(langue);

        Resultat<LangueDto> resultat = await new ModifierLangue(_langues, _uniteDeTravail)
            .ExecuterAsync(new ModifierLangueCommande(langue.Id, "Anglais (général)", "us", "#0f766e", "Cours du soir", 20_000m));

        Assert.True(resultat.EstSucces);
        Assert.Equal("Anglais (général)", resultat.Valeur!.Nom);
        Assert.Equal("en", resultat.Valeur.Code);
        Assert.Equal("us", resultat.Valeur.Drapeau);
        Assert.Equal(20_000m, resultat.Valeur.FraisInscription);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Modifier_une_langue_inconnue_renvoie_introuvable()
    {
        Resultat<LangueDto> resultat = await new ModifierLangue(_langues, _uniteDeTravail)
            .ExecuterAsync(new ModifierLangueCommande(Guid.NewGuid(), "Anglais", null, null, null, 0m));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    // --- Tarifs ---

    [Fact]
    public async Task Le_prix_d_un_tarif_est_modifie()
    {
        Tarif tarif = Tarif.Creer(Guid.NewGuid(), Guid.NewGuid(), Niveau.B1, Montant.Creer(25_000m));
        _tarifs.Ajouter(tarif);

        Resultat<TarifDto> resultat = await new ModifierTarif(_tarifs, _uniteDeTravail)
            .ExecuterAsync(new ModifierTarifCommande(tarif.Id, 30_000m));

        Assert.True(resultat.EstSucces);
        Assert.Equal(30_000m, resultat.Valeur!.Prix);
        Assert.Equal(Niveau.B1, resultat.Valeur.Niveau);
        Assert.Equal(1, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Modifier_un_tarif_inconnu_renvoie_introuvable()
    {
        Resultat<TarifDto> resultat = await new ModifierTarif(_tarifs, _uniteDeTravail)
            .ExecuterAsync(new ModifierTarifCommande(Guid.NewGuid(), 30_000m));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }
}
