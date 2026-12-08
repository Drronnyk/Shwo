using Shwo.Application.Apprenants;
using Shwo.Application.Common;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Apprenants;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests;

public class RechercherApprenantsTests
{
    private readonly FauxApprenantDepot _apprenants = new();
    private readonly Guid _douala = Guid.NewGuid();

    public RechercherApprenantsTests()
    {
        _apprenants.Ajouter(Apprenant.Creer("Mbarga", "Aïcha", Telephone.Creer("677123456"), null, LangueInterface.Francais, _douala));
        _apprenants.Ajouter(Apprenant.Creer("Nkoulou", "Paul", Telephone.Creer("699887766"), null, LangueInterface.Anglais, _douala));
    }

    [Fact]
    public async Task Une_recherche_par_nom_renvoie_les_apprenants_correspondants()
    {
        IReadOnlyList<ApprenantDto> resultats = await new RechercherApprenants(_apprenants, FauxPerimetre.Tous)
            .ExecuterAsync(new RechercherApprenantsRequete("mbar", null));

        ApprenantDto aicha = Assert.Single(resultats);
        Assert.Equal("+237677123456", aicha.Telephone);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" m ")]
    public async Task Une_recherche_de_moins_de_deux_caracteres_ne_renvoie_rien(string texte)
    {
        IReadOnlyList<ApprenantDto> resultats = await new RechercherApprenants(_apprenants, FauxPerimetre.Tous)
            .ExecuterAsync(new RechercherApprenantsRequete(texte, null));

        Assert.Empty(resultats);
    }

    [Fact]
    public async Task Obtenir_un_apprenant_inconnu_renvoie_introuvable()
    {
        Resultat<ApprenantDto> resultat = await new ObtenirApprenant(_apprenants, FauxPerimetre.Tous).ExecuterAsync(Guid.NewGuid());

        Assert.Equal("introuvable", resultat.Erreur!.Code);
    }

    [Fact]
    public async Task Obtenir_un_apprenant_connu_renvoie_ses_informations()
    {
        Apprenant paul = _apprenants.Apprenants[1];

        Resultat<ApprenantDto> resultat = await new ObtenirApprenant(_apprenants, FauxPerimetre.Tous).ExecuterAsync(paul.Id);

        Assert.Equal("Paul", resultat.Valeur!.Prenom);
        Assert.Equal(LangueInterface.Anglais, resultat.Valeur.LangueInterface);
    }
}
