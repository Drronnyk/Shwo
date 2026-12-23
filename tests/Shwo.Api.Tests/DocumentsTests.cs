using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// L'onglet Documents de bout en bout : le directeur crée un manuel, la secrétaire le met en stock dans son site.
/// </summary>
public sealed class DocumentsTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    [Fact]
    public async Task Le_directeur_cree_un_manuel_et_la_secretaire_le_met_en_stock_dans_son_site()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid akwa = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa documents {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid bastos = (await directeur.PosterAsync("/api/sites", new { nom = $"Bastos documents {n}", ville = "Yaoundé" }, HttpStatusCode.Created)).EnGuid();
        Guid allemand = (await directeur.PosterAsync("/api/langues", new { nom = $"Allemand {n}", code = Outils.CodeLangue() }, HttpStatusCode.Created)).EnGuid();
        string email = $"secretaire.documents{n}@shwo.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId = akwa }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");

        // Le catalogue est au directeur.
        string titre = $"Menschen A1 {n}";
        object manuel = new { titre, langueId = allemand, niveau = "A1", prix = 15000 };
        await secretaire.PosterAsync("/api/documents", manuel, HttpStatusCode.Forbidden);
        JsonElement cree = await directeur.PosterAsync("/api/documents", manuel, HttpStatusCode.Created);
        Guid id = cree.Champ("id");
        Assert.Equal("A1", cree.GetProperty("niveau").GetString());
        await directeur.PosterAsync("/api/documents", manuel, HttpStatusCode.Conflict);
        await directeur.PosterAsync("/api/documents", new { titre = "Cahier", niveau = "B1", prix = 1000 }, HttpStatusCode.BadRequest);

        // Le stock : chaque site le sien, la secrétaire seulement dans le sien.
        JsonElement apresEntree = await secretaire.PosterAsync($"/api/documents/{id}/stock", new { siteId = akwa, quantite = 20 }, HttpStatusCode.OK);
        Assert.Equal(20, apresEntree.GetProperty("stocks")[0].GetProperty("quantite").GetInt32());
        await secretaire.PosterAsync($"/api/documents/{id}/stock", new { siteId = bastos, quantite = 5 }, HttpStatusCode.NotFound);
        await secretaire.PosterAsync($"/api/documents/{id}/stock", new { siteId = akwa, quantite = 0 }, HttpStatusCode.BadRequest);
        await directeur.PosterAsync($"/api/documents/{id}/stock", new { siteId = bastos, quantite = 3 }, HttpStatusCode.OK);

        JsonElement vuParLaSecretaire = (await secretaire.LireAsync("/api/documents")).EnumerateArray().Single(d => d.Champ("id") == id);
        Assert.Equal(1, vuParLaSecretaire.GetProperty("stocks").GetArrayLength());
        JsonElement vuParLeDirecteur = (await directeur.LireAsync("/api/documents")).EnumerateArray().Single(d => d.Champ("id") == id);
        Assert.Equal(2, vuParLeDirecteur.GetProperty("stocks").GetArrayLength());

        JsonElement historique = await secretaire.LireAsync($"/api/documents/{id}/mouvements");
        JsonElement entree = Assert.Single(historique.EnumerateArray());
        Assert.Equal(("Entree", 20), (entree.GetProperty("type").GetString(), entree.GetProperty("quantite").GetInt32()));
        await secretaire.LireAsync($"/api/documents/{id}/mouvements?siteId={bastos}", HttpStatusCode.NotFound);

        // Retiré du catalogue, il ne se met plus en stock.
        await directeur.PosterAsync($"/api/documents/{id}/retrait", new { }, HttpStatusCode.OK);
        await secretaire.PosterAsync($"/api/documents/{id}/stock", new { siteId = akwa, quantite = 2 }, HttpStatusCode.Conflict);
        await directeur.PosterAsync($"/api/documents/{id}/remise-en-vente", new { }, HttpStatusCode.OK);

        JsonElement modifie = await directeur.ModifierAsync(
            $"/api/documents/{id}", new { titre, langueId = allemand, niveau = "A1", prix = 16500 }, HttpStatusCode.OK);
        Assert.Equal(16500m, modifie.GetProperty("prix").GetDecimal());
    }

    [Fact]
    public async Task Un_centre_ne_voit_pas_les_documents_d_un_autre()
    {
        HttpClient directeur = await api.DirecteurAsync();
        Guid id = (await directeur.PosterAsync(
            "/api/documents", new { titre = $"Dictionnaire {Outils.Unique()}", prix = 8000 }, HttpStatusCode.Created)).Champ("id");

        HttpClient autre = await api.DirecteurDUnAutreCentreAsync();

        Assert.DoesNotContain((await autre.LireAsync("/api/documents")).EnumerateArray(), d => d.Champ("id") == id);
        await autre.PosterAsync($"/api/documents/{id}/retrait", new { }, HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Il_faut_etre_connecte()
    {
        await api.CreateClient().LireAsync("/api/documents", HttpStatusCode.Unauthorized);
    }
}
