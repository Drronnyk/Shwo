using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// J17 : deux centres de langues dans la même base. Le directeur de l'un ne voit ni ne touche
/// rien de l'autre, quelle que soit la route.
/// </summary>
public sealed class IsolationCentresTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    [Fact]
    public async Task Un_directeur_ne_voit_ni_les_sites_ni_les_langues_ni_les_comptes_d_un_autre_centre()
    {
        HttpClient directeurA = await api.DirecteurAsync();
        HttpClient directeurB = await api.DirecteurDUnAutreCentreAsync();
        int n = Outils.Unique();

        Guid siteA = (await directeurA.PosterAsync("/api/sites", new { nom = $"Site A {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        await directeurA.PosterAsync(
            "/api/utilisateurs",
            new { email = $"secretaire-a{n}@tests.cm", motDePasse = "Secretaire2026!", role = "Secretaire", siteId = siteA },
            HttpStatusCode.Created);

        JsonElement sitesB = await directeurB.LireAsync("/api/sites");
        JsonElement comptesB = await directeurB.LireAsync("/api/utilisateurs");
        JsonElement languesB = await directeurB.LireAsync("/api/langues");

        Assert.DoesNotContain(sitesB.EnumerateArray(), s => s.Champ("id") == siteA);
        Assert.DoesNotContain(comptesB.EnumerateArray(), c => c.GetProperty("email").GetString() == $"secretaire-a{n}@tests.cm");
        Assert.Equal(0, languesB.GetArrayLength());
    }

    [Fact]
    public async Task Un_directeur_ne_peut_pas_modifier_le_site_d_un_autre_centre()
    {
        HttpClient directeurA = await api.DirecteurAsync();
        HttpClient directeurB = await api.DirecteurDUnAutreCentreAsync();
        int n = Outils.Unique();
        Guid siteA = (await directeurA.PosterAsync("/api/sites", new { nom = $"Site gardé {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();

        await directeurB.ModifierAsync($"/api/sites/{siteA}", new { nom = "Piraté", ville = "Ailleurs" }, HttpStatusCode.NotFound);

        JsonElement sitesA = await directeurA.LireAsync("/api/sites");
        Assert.Equal($"Site gardé {n}", sitesA.EnumerateArray().Single(s => s.Champ("id") == siteA).GetProperty("nom").GetString());
    }

    [Fact]
    public async Task Chaque_centre_cree_ses_propres_sites()
    {
        HttpClient directeurB = await api.DirecteurDUnAutreCentreAsync();

        Guid siteB = (await directeurB.PosterAsync("/api/sites", new { nom = "Bastos", ville = "Yaoundé" }, HttpStatusCode.Created)).EnGuid();

        JsonElement sitesB = await directeurB.LireAsync("/api/sites");
        Assert.Equal([siteB], sitesB.EnumerateArray().Select(s => s.Champ("id")));
    }
}
