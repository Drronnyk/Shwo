using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// L'onglet Personnel, de bout en bout : seul le directeur y accède ; il enregistre, modifie,
/// change le poste et désactive un membre.
/// </summary>
public sealed class PersonnelTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    [Fact]
    public async Task Le_directeur_gere_le_personnel_et_la_secretaire_n_y_a_pas_acces()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid akwa = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa personnel {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid bastos = (await directeur.PosterAsync("/api/sites", new { nom = $"Bastos personnel {n}", ville = "Yaoundé" }, HttpStatusCode.Created)).EnGuid();
        Guid anglais = (await directeur.PosterAsync("/api/langues", new { nom = "Anglais", code = Outils.CodeLangue() }, HttpStatusCode.Created)).EnGuid();

        JsonElement cree = await directeur.PosterAsync(
            "/api/personnel",
            new { nom = "Abena", prenom = "Jules", telephone = "+237 677 12 34 56", role = "Enseignant", siteId = akwa, languesEnseignees = new[] { anglais } },
            HttpStatusCode.Created);
        Guid id = cree.Champ("id");
        Assert.Equal("Enseignant", cree.GetProperty("role").GetString());
        Assert.True(cree.GetProperty("actif").GetBoolean());

        // Un enseignant sans langue : le domaine refuse, avec un message lisible.
        await directeur.PosterAsync(
            "/api/personnel",
            new { nom = "Fouda", prenom = "Anne", telephone = "677123456", role = "Enseignant", siteId = akwa, languesEnseignees = Array.Empty<Guid>() },
            HttpStatusCode.BadRequest);

        JsonElement modifie = await directeur.ModifierAsync(
            $"/api/personnel/{id}",
            new { nom = "Abena Mvogo", prenom = "Jules", telephone = "699001122", email = "jules@exemple.cm", languesEnseignees = new[] { anglais } },
            HttpStatusCode.OK);
        Assert.Equal("Abena Mvogo", modifie.GetProperty("nom").GetString());

        JsonElement mute = await directeur.ModifierAsync(
            $"/api/personnel/{id}/poste",
            new { role = "Secretaire", siteId = bastos, languesEnseignees = Array.Empty<Guid>() },
            HttpStatusCode.OK);
        Assert.Equal(bastos, mute.Champ("siteId"));

        JsonElement listeBastos = await directeur.LireAsync($"/api/personnel/liste?siteId={bastos}&role=Secretaire");
        Assert.Equal(1, listeBastos.GetProperty("totalFiltre").GetInt32());

        await directeur.PosterAsync($"/api/personnel/{id}/desactivation", new { }, HttpStatusCode.OK);
        await directeur.PosterAsync($"/api/personnel/{id}/desactivation", new { }, HttpStatusCode.Conflict);
        JsonElement reactive = await directeur.PosterAsync($"/api/personnel/{id}/reactivation", new { }, HttpStatusCode.OK);
        Assert.True(reactive.GetProperty("actif").GetBoolean());

        string email = $"secretaire-personnel{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId = akwa }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");
        await secretaire.LireAsync($"/api/personnel/liste?siteId={akwa}", HttpStatusCode.Forbidden);
        await secretaire.LireAsync($"/api/personnel/{id}", HttpStatusCode.Forbidden);
    }
}
