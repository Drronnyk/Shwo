using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>La position d'un site de bout en bout : le directeur la place et la retire, la secrétaire la lit.</summary>
public sealed class PositionSitesTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    [Fact]
    public async Task Le_directeur_place_un_site_sur_la_carte_et_la_secretaire_ne_peut_que_le_lire()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        int n = Outils.Unique();
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Site carte {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        string email = $"secretaire-carte{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");
        string adresse = $"/api/sites/{siteId}/position";

        await directeur.ModifierAsync(adresse, new { latitude = 4.0511, longitude = 9.7021 }, HttpStatusCode.OK);

        JsonElement position = Assert.Single((await secretaire.LireAsync("/api/sites")).EnumerateArray()).GetProperty("position");
        Assert.Equal((4.0511m, 9.7021m), (position.GetProperty("latitude").GetDecimal(), position.GetProperty("longitude").GetDecimal()));

        await secretaire.ModifierAsync(adresse, new { latitude = 1, longitude = 1 }, HttpStatusCode.Forbidden);
        await directeur.ModifierAsync(adresse, new { latitude = 97, longitude = 9.7 }, HttpStatusCode.BadRequest);
        // Une coordonnée oubliée ne doit pas devenir 0 : le site partirait dans le golfe de Guinée.
        await directeur.ModifierAsync(adresse, new { latitude = 4.0511 }, HttpStatusCode.BadRequest);

        Assert.Equal(HttpStatusCode.Forbidden, (await secretaire.DeleteAsync(adresse)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await directeur.DeleteAsync(adresse)).StatusCode);
        JsonElement retire = Assert.Single((await directeur.LireAsync("/api/sites")).EnumerateArray());
        Assert.Equal(JsonValueKind.Null, retire.GetProperty("position").ValueKind);
    }

    [Fact]
    public async Task Le_site_d_un_autre_centre_est_introuvable()
    {
        HttpClient voisin = await api.DirecteurDUnAutreCentreAsync();
        Guid siteVoisin = (await voisin.PosterAsync(
            "/api/sites", new { nom = $"Site voisin {Outils.Unique()}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();

        await directeur.ModifierAsync($"/api/sites/{siteVoisin}/position", new { latitude = 4, longitude = 9 }, HttpStatusCode.NotFound);
    }
}
