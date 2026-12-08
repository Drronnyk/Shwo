using Shwo.Application.Common;
using Shwo.Application.Referentiel;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Tests;

public class ReferentielTests
{
    private readonly FauxLangueDepot _langues = new();
    private readonly FauxTarifDepot _tarifs = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    [Fact]
    public async Task Une_langue_est_creee_avec_son_code_normalise()
    {
        Resultat<Guid> resultat = await new CreerLangue(_langues, _uniteDeTravail)
            .ExecuterAsync(new CreerLangueCommande("Allemand", "DE"));

        Assert.True(resultat.EstSucces);
        Assert.Equal("de", Assert.Single(_langues.Langues).Code);
    }

    [Fact]
    public async Task Une_langue_au_code_deja_utilise_est_refusee()
    {
        _langues.Ajouter(Langue.Creer("Anglais", "en"));

        Resultat<Guid> resultat = await new CreerLangue(_langues, _uniteDeTravail)
            .ExecuterAsync(new CreerLangueCommande("English", "EN"));

        Assert.Equal("conflit", resultat.Erreur!.Code);
        Assert.Equal(0, _uniteDeTravail.NombreDeSauvegardes);
    }

    [Fact]
    public async Task Un_tarif_est_cree_pour_une_langue_existante()
    {
        Langue anglais = Langue.Creer("Anglais", "en");
        _langues.Ajouter(anglais);

        Resultat<Guid> resultat = await new CreerTarif(_langues, _tarifs, _uniteDeTravail)
            .ExecuterAsync(new CreerTarifCommande(anglais.Id, Niveau.B1, 25_000m, 10_000m));

        Assert.True(resultat.EstSucces);
        TarifDto tarif = Assert.Single(await new ListerTarifs(_tarifs).ExecuterAsync());
        Assert.Equal(25_000m, tarif.Mensualite);
    }

    [Fact]
    public async Task Un_tarif_pour_une_langue_inconnue_est_refuse()
    {
        Resultat<Guid> resultat = await new CreerTarif(_langues, _tarifs, _uniteDeTravail)
            .ExecuterAsync(new CreerTarifCommande(Guid.NewGuid(), Niveau.B1, 25_000m, 0m));

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Un_second_tarif_pour_la_meme_langue_et_le_meme_niveau_est_refuse()
    {
        Langue anglais = Langue.Creer("Anglais", "en");
        _langues.Ajouter(anglais);
        CreerTarif creerTarif = new(_langues, _tarifs, _uniteDeTravail);
        await creerTarif.ExecuterAsync(new CreerTarifCommande(anglais.Id, Niveau.B1, 25_000m, 0m));

        Resultat<Guid> doublon = await creerTarif.ExecuterAsync(new CreerTarifCommande(anglais.Id, Niveau.B1, 30_000m, 0m));

        Assert.Equal("conflit", doublon.Erreur!.Code);
        Assert.Single(_tarifs.Tarifs);
    }
}
