using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Application.Tests.Fakes;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Tests;

/// <summary>Le catalogue des forfaits : l'administrateur de la plateforme le règle, la page d'accueil n'en montre que les publiés.</summary>
public class ForfaitsTests
{
    private readonly FauxForfaitDepot _forfaits = new();
    private readonly FausseUniteDeTravail _uniteDeTravail = new();

    private static SaisieForfait Saisie(string nom, decimal? prix = null, bool publie = true, bool misEnAvant = false) =>
        new(nom, "Pour essayer", prix, null, new LimitesForfait(100, 5, 1, 500, 0), "Support par e-mail", misEnAvant, publie);

    private async Task<IReadOnlyList<ForfaitDto>> CreerAsync(SaisieForfait saisie)
    {
        Resultat<IReadOnlyList<ForfaitDto>> resultat = await new CreerForfait(_forfaits, _uniteDeTravail).ExecuterAsync(saisie);
        Assert.True(resultat.EstSucces, resultat.Erreur?.Message);
        return resultat.Valeur!;
    }

    private Task<Resultat<IReadOnlyList<ForfaitDto>>> ModifierAsync(Guid id, SaisieForfait saisie) =>
        new ModifierForfait(_forfaits, _uniteDeTravail).ExecuterAsync(id, saisie);

    [Fact]
    public async Task Un_nouveau_forfait_se_range_a_la_fin()
    {
        await CreerAsync(Saisie("Essentiel"));
        IReadOnlyList<ForfaitDto> liste = await CreerAsync(Saisie("Croissance", prix: 25_000));

        Assert.Equal(["Essentiel", "Croissance"], liste.Select(f => f.Nom));
        Assert.Null(liste[0].PrixMensuelFcfa);
        Assert.Equal(25_000, liste[1].PrixMensuelFcfa);
    }

    [Fact]
    public async Task Le_public_ne_voit_que_les_forfaits_publies()
    {
        await CreerAsync(Saisie("Essentiel"));
        await CreerAsync(Saisie("Brouillon", publie: false));

        Assert.Equal(["Essentiel"], (await new ListerForfaits(_forfaits).PubliesAsync()).Select(f => f.Nom));
        Assert.Equal(2, (await new ListerForfaits(_forfaits).TousAsync()).Count);
    }

    [Fact]
    public async Task Un_seul_forfait_est_mis_en_avant_a_la_fois()
    {
        await CreerAsync(Saisie("Essentiel", misEnAvant: true));
        IReadOnlyList<ForfaitDto> liste = await CreerAsync(Saisie("Croissance", misEnAvant: true));
        Assert.Equal([false, true], liste.Select(f => f.MisEnAvant));

        liste = (await ModifierAsync(liste[0].Id, Saisie("Essentiel", misEnAvant: true))).Valeur!;
        Assert.Equal([true, false], liste.Select(f => f.MisEnAvant));
    }

    [Fact]
    public async Task Deux_forfaits_ne_portent_pas_le_meme_nom()
    {
        await CreerAsync(Saisie("Essentiel"));
        IReadOnlyList<ForfaitDto> liste = await CreerAsync(Saisie("Croissance"));

        Resultat<IReadOnlyList<ForfaitDto>> creation =
            await new CreerForfait(_forfaits, _uniteDeTravail).ExecuterAsync(Saisie(" essentiel "));
        Assert.Equal("conflit", creation.Erreur!.Code);
        Assert.Equal("conflit", (await ModifierAsync(liste[1].Id, Saisie("ESSENTIEL"))).Erreur!.Code);

        // Garder son propre nom n'est pas un doublon.
        Assert.True((await ModifierAsync(liste[0].Id, Saisie("Essentiel", prix: 10_000))).EstSucces);
    }

    [Fact]
    public async Task L_ordre_choisi_est_celui_de_la_page()
    {
        await CreerAsync(Saisie("Essentiel"));
        IReadOnlyList<ForfaitDto> liste = await CreerAsync(Saisie("Croissance"));
        OrdonnerForfaits ordonner = new(_forfaits, _uniteDeTravail);

        IReadOnlyList<ForfaitDto> apres = (await ordonner.ExecuterAsync(new([liste[1].Id, liste[0].Id]))).Valeur!;
        Assert.Equal(["Croissance", "Essentiel"], apres.Select(f => f.Nom));

        // Une liste incomplète ou en double : un autre onglet a changé le catalogue entre-temps.
        Assert.Equal("conflit", (await ordonner.ExecuterAsync(new([liste[1].Id]))).Erreur!.Code);
        Assert.Equal("conflit", (await ordonner.ExecuterAsync(new([liste[1].Id, liste[1].Id]))).Erreur!.Code);
    }

    [Fact]
    public async Task Supprimer_retire_le_forfait_et_un_inconnu_est_introuvable()
    {
        IReadOnlyList<ForfaitDto> liste = await CreerAsync(Saisie("Essentiel"));
        SupprimerForfait supprimer = new(_forfaits, _uniteDeTravail);

        Assert.Empty((await supprimer.ExecuterAsync(liste[0].Id)).Valeur!);
        Assert.Equal("introuvable", (await supprimer.ExecuterAsync(liste[0].Id)).Erreur!.Code);
        Assert.Equal("introuvable", (await ModifierAsync(liste[0].Id, Saisie("Essentiel"))).Erreur!.Code);
    }
}
