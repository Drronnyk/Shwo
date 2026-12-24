using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>Les forfaits, de l'écran de l'administrateur jusqu'à la page d'accueil publique, avec la vraie base.</summary>
public sealed class ForfaitsTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private const string Admin = "/api/plateforme/forfaits";
    private const string Public = "/api/forfaits";

    private static object Saisie(string nom, decimal? prix, bool publie = true, bool misEnAvant = false, int etudiants = 100) => new
    {
        nom,
        pourQui = "Pour essayer",
        prixMensuelFcfa = prix,
        prixImportFcfa = (decimal?)null,
        limites = new { etudiants, comptes = 5, emplacements = 1, emailsParMois = (int?)null, smsParMois = 0 },
        support = "Support par e-mail",
        misEnAvant,
        publie,
    };

    private static string[] Noms(JsonElement liste) =>
        liste.EnumerateArray().Select(f => f.GetProperty("nom").GetString()!).ToArray();

    private static JsonElement Forfait(JsonElement liste, string nom) =>
        liste.EnumerateArray().Single(f => f.GetProperty("nom").GetString() == nom);

    [Fact]
    public async Task L_administrateur_regle_les_forfaits_et_la_page_publique_suit()
    {
        HttpClient administrateur = await api.DirecteurAsync();
        HttpClient visiteur = api.CreateClient();

        // Au départ : les trois forfaits que la migration a posés.
        JsonElement depart = await visiteur.LireAsync(Public);
        Assert.Equal(["Essentiel", "Croissance", "Réseau"], Noms(depart));
        Assert.Equal([15_000m, 35_000m, 75_000m], depart.EnumerateArray().Select(f => f.GetProperty("prixMensuelFcfa").GetDecimal()));
        Assert.True(Forfait(depart, "Croissance").GetProperty("misEnAvant").GetBoolean());
        Assert.Equal(JsonValueKind.Null, Forfait(depart, "Réseau").GetProperty("limites").GetProperty("etudiants").ValueKind);

        // Un prix changé se voit tout de suite, et la mise en avant change de forfait.
        Guid essentiel = Forfait(depart, "Essentiel").Champ("id");
        await administrateur.ModifierAsync(
            $"{Admin}/{essentiel}", Saisie("Essentiel", 18_000, misEnAvant: true, etudiants: 80), HttpStatusCode.OK);
        JsonElement apres = await visiteur.LireAsync(Public);
        Assert.Equal(18_000, Forfait(apres, "Essentiel").GetProperty("prixMensuelFcfa").GetDecimal());
        Assert.Equal(80, Forfait(apres, "Essentiel").GetProperty("limites").GetProperty("etudiants").GetInt32());
        Assert.False(Forfait(apres, "Croissance").GetProperty("misEnAvant").GetBoolean());

        // Un prix vide se lit « sur demande ».
        await administrateur.ModifierAsync($"{Admin}/{essentiel}", Saisie("Essentiel", null), HttpStatusCode.OK);
        apres = await visiteur.LireAsync(Public);
        Assert.Equal(JsonValueKind.Null, Forfait(apres, "Essentiel").GetProperty("prixMensuelFcfa").ValueKind);

        // Un forfait masqué reste chez l'administrateur.
        JsonElement liste = await administrateur.PosterAsync(Admin, Saisie("Brouillon", 1_000, publie: false), HttpStatusCode.OK);
        Assert.Equal("Brouillon", Noms(liste)[^1]);
        Assert.DoesNotContain("Brouillon", Noms(await visiteur.LireAsync(Public)));

        // L'ordre et la suppression.
        await administrateur.ModifierAsync(
            $"{Admin}/ordre", new { ids = liste.EnumerateArray().Reverse().Select(f => f.Champ("id")) }, HttpStatusCode.OK);
        Assert.Equal(["Réseau", "Croissance", "Essentiel"], Noms(await visiteur.LireAsync(Public)));
        HttpResponseMessage suppression = await administrateur.DeleteAsync($"{Admin}/{Forfait(liste, "Brouillon").Champ("id")}");
        Assert.Equal(HttpStatusCode.OK, suppression.StatusCode);
        Assert.Equal(3, (await administrateur.LireAsync(Admin)).GetArrayLength());
    }

    [Fact]
    public async Task Une_saisie_impossible_est_refusee_avec_une_explication()
    {
        HttpClient administrateur = await api.DirecteurAsync();

        JsonElement refus = await administrateur.PosterAsync(Admin, Saisie("Vide", null, etudiants: 0), HttpStatusCode.BadRequest);

        Assert.Contains("étudiants", refus.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Seul_l_administrateur_de_la_plateforme_regle_les_forfaits()
    {
        await api.CreateClient().LireAsync(Admin, HttpStatusCode.Unauthorized);

        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        await directeur.LireAsync(Admin, HttpStatusCode.Forbidden);
        await directeur.PosterAsync(Admin, Saisie("Pirate", 1), HttpStatusCode.Forbidden);
    }
}
