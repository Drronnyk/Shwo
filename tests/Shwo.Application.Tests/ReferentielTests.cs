using Shwo.Application.Common;
using Shwo.Application.Referentiel;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

public class ReferentielTests
{
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxSiteDepot _sites = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();
    private readonly Site _akwa = Site.Creer("Akwa", "Douala");

    public ReferentielTests()
    {
        _sites.Ajouter(_akwa);
    }

    private CreerTarif CreerTarif() => new(_langues, _sites, _tarifs, _uniteDeTravail);

    [Fact]
    public async Task Une_langue_est_creee_avec_son_code_normalise()
    {
        Resultat<Guid> resultat = await new CreerLangue(_langues, _sites, _uniteDeTravail)
            .ExecuterAsync(new CreerLangueCommande("Allemand", "DE"));

        Assert.True(resultat.EstSucces);
        Assert.Equal("de", Assert.Single(_langues.Langues).Code);
    }

    [Fact]
    public async Task Une_langue_est_creee_avec_ses_informations_et_ses_niveaux_et_sans_site_si_aucun_n_est_donne()
    {
        await new CreerLangue(_langues, _sites, _uniteDeTravail).ExecuterAsync(new CreerLangueCommande(
            "Anglais", "en", "us", "#1d4ed8", "Anglais général", 15_000m,
            [new NiveauLangueDto(Niveau.A2, 10), new NiveauLangueDto(Niveau.A1, 12)]));

        Langue langue = Assert.Single(_langues.Langues);
        Assert.Equal("us", langue.Drapeau);
        Assert.Equal("#1d4ed8", langue.Couleur);
        Assert.Equal(Montant.Creer(15_000m), langue.FraisInscription);
        Assert.Equal([Niveau.A1, Niveau.A2], langue.Niveaux.Select(n => n.Niveau));
        Assert.Empty(langue.SitesActifs);
    }

    [Fact]
    public async Task Une_langue_est_ouverte_des_sa_creation_sur_le_site_du_directeur()
    {
        await new CreerLangue(_langues, _sites, _uniteDeTravail)
            .ExecuterAsync(new CreerLangueCommande("Allemand", "de", Sites: [_akwa.Id]));

        Assert.Equal([_akwa.Id], Assert.Single(_langues.Langues).SitesActifs);
    }

    [Fact]
    public async Task Une_langue_ouverte_sur_un_site_inconnu_est_refusee()
    {
        Resultat<Guid> resultat = await new CreerLangue(_langues, _sites, _uniteDeTravail)
            .ExecuterAsync(new CreerLangueCommande("Allemand", "de", Sites: [Guid.NewGuid()]));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
        Assert.Empty(_langues.Langues);
    }

    [Fact]
    public async Task Une_langue_au_code_deja_utilise_est_refusee()
    {
        _langues.Ajouter(Langue.Creer("Anglais", "en"));

        Resultat<Guid> resultat = await new CreerLangue(_langues, _sites, _uniteDeTravail)
            .ExecuterAsync(new CreerLangueCommande("English", "EN"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_tarif_est_cree_pour_une_langue_et_un_site_existants()
    {
        Langue anglais = Langue.Creer("Anglais", "en");
        _langues.Ajouter(anglais);

        Resultat<Guid> resultat = await CreerTarif().ExecuterAsync(new CreerTarifCommande(anglais.Id, _akwa.Id, Niveau.B1, 25_000m));

        Assert.True(resultat.EstSucces);
        TarifDto tarif = Assert.Single(await new ListerTarifs(_tarifs).ExecuterAsync());
        Assert.Equal(25_000m, tarif.Prix);
        Assert.Equal(_akwa.Id, tarif.SiteId);
    }

    [Fact]
    public async Task Un_tarif_pour_une_langue_ou_un_site_inconnu_est_refuse()
    {
        Langue anglais = Langue.Creer("Anglais", "en");
        _langues.Ajouter(anglais);

        Resultat<Guid> sansLangue = await CreerTarif().ExecuterAsync(new CreerTarifCommande(Guid.NewGuid(), _akwa.Id, Niveau.B1, 25_000m));
        Resultat<Guid> sansSite = await CreerTarif().ExecuterAsync(new CreerTarifCommande(anglais.Id, Guid.NewGuid(), Niveau.B1, 25_000m));

        Assert.Equal("introuvable", sansLangue.Erreur!.Code);
        Assert.Equal("introuvable", sansSite.Erreur!.Code);
    }

    [Fact]
    public async Task Un_second_tarif_pour_la_meme_langue_le_meme_niveau_et_le_meme_site_est_refuse()
    {
        Langue anglais = Langue.Creer("Anglais", "en");
        _langues.Ajouter(anglais);
        Site bastos = Site.Creer("Bastos", "Yaoundé");
        _sites.Ajouter(bastos);
        await CreerTarif().ExecuterAsync(new CreerTarifCommande(anglais.Id, _akwa.Id, Niveau.B1, 25_000m));

        Resultat<Guid> doublon = await CreerTarif().ExecuterAsync(new CreerTarifCommande(anglais.Id, _akwa.Id, Niveau.B1, 30_000m));
        Resultat<Guid> autreSite = await CreerTarif().ExecuterAsync(new CreerTarifCommande(anglais.Id, bastos.Id, Niveau.B1, 30_000m));

        Assert.Equal("conflit", doublon.Erreur!.Code);
        Assert.True(autreSite.EstSucces);
        Assert.Equal(2, _tarifs.Tarifs.Count);
    }
}
