using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>La photo de chaque sorte de fiche, de bout en bout, avec les droits de la fiche.</summary>
public sealed class PhotosTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private static readonly byte[] Png = EnTetePng(0x01, 0xF4); // 500 × 500

    private static byte[] EnTetePng(byte fort, byte faible) =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, fort, faible, 0, 0, fort, faible, 8, 6, 0, 0, 0];

    private static async Task<HttpStatusCode> ImporterAsync(HttpClient client, string url, byte[] octets)
    {
        ByteArrayContent fichier = new(octets);
        fichier.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        using MultipartFormDataContent formulaire = new() { { fichier, "fichier", "photo.png" } };
        return (await client.PutAsync(url, formulaire)).StatusCode;
    }

    [Fact]
    public async Task Chaque_fiche_a_sa_photo_et_les_droits_de_la_fiche_s_appliquent()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid akwa = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa photos {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid bastos = (await directeur.PosterAsync("/api/sites", new { nom = $"Bastos photos {n}", ville = "Yaoundé" }, HttpStatusCode.Created)).EnGuid();
        Guid langueId = (await directeur.PosterAsync("/api/langues", new { nom = $"Allemand {n}", code = Outils.CodeLangue() }, HttpStatusCode.Created)).EnGuid();
        HttpClient secretaire = await SecretaireAsync(directeur, akwa, $"akwa.photos{n}@shwo.cm");
        HttpClient ailleurs = await SecretaireAsync(directeur, bastos, $"bastos.photos{n}@shwo.cm");

        Guid apprenant = (await secretaire.PosterAsync(
            "/api/apprenants", new { nom = "Ndongo", prenom = "Paul", telephone = "677 00 11 22", langueInterface = "Francais", siteId = akwa, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid membre = (await directeur.PosterAsync(
            "/api/personnel", new { nom = "Ndi", prenom = "Rose", telephone = "677 30 04 12", role = "Secretaire", siteId = akwa, languesEnseignees = Array.Empty<Guid>(), dossier = Outils.Dossier() },
            HttpStatusCode.Created)).Champ("id");
        Guid examen = (await directeur.PosterAsync(
            "/api/examens", new { nom = $"Examen {n}", langueId, niveau = "B1" }, HttpStatusCode.Created)).Champ("id");
        Guid document = (await directeur.PosterAsync(
            "/api/documents", new { titre = $"Manuel {n}", prix = 5000 }, HttpStatusCode.Created)).Champ("id");

        // La secrétaire tient les apprenants de son site ; le reste est au directeur.
        string visage = $"/api/apprenants/{apprenant}/photo";
        await secretaire.LireAsync(visage, HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.OK, await ImporterAsync(secretaire, visage, Png));
        Assert.Equal(HttpStatusCode.NotFound, await ImporterAsync(ailleurs, visage, Png));
        await ailleurs.LireAsync(visage, HttpStatusCode.NotFound);
        foreach (string url in new[] { $"/api/personnel/{membre}/photo", $"/api/examens/{examen}/photo", $"/api/documents/{document}/photo" })
        {
            Assert.Equal(HttpStatusCode.Forbidden, await ImporterAsync(secretaire, url, Png));
            Assert.Equal(HttpStatusCode.OK, await ImporterAsync(directeur, url, Png));
            Assert.Equal(Png, await directeur.GetByteArrayAsync(url));
        }

        HttpResponseMessage image = await secretaire.GetAsync(visage);
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
        Assert.True(image.Headers.CacheControl!.Private);

        // Les listes et les fiches disent s'il y a une photo.
        Assert.NotEqual(JsonValueKind.Null, (await secretaire.LireAsync($"/api/apprenants/{apprenant}")).GetProperty("photoModifieeLe").ValueKind);
        JsonElement liste = await secretaire.LireAsync("/api/apprenants/liste");
        Assert.NotEqual(JsonValueKind.Null, liste.GetProperty("apprenants")[0].GetProperty("photoModifieeLe").ValueKind);
        Assert.NotEqual(JsonValueKind.Null, (await directeur.LireAsync($"/api/personnel/{membre}")).GetProperty("photoModifieeLe").ValueKind);

        Assert.Equal(HttpStatusCode.OK, (await secretaire.DeleteAsync(visage)).StatusCode);
        await secretaire.LireAsync(visage, HttpStatusCode.NotFound);
        Assert.Equal(JsonValueKind.Null, (await secretaire.LireAsync($"/api/apprenants/{apprenant}")).GetProperty("photoModifieeLe").ValueKind);

        // Les règles du logo : 500 × 500 au moins, une vraie image.
        Assert.Equal(HttpStatusCode.BadRequest, await ImporterAsync(secretaire, visage, EnTetePng(0x01, 0xF3)));
        Assert.Equal(HttpStatusCode.BadRequest, await ImporterAsync(secretaire, visage, [.. "%PDF-1.7"u8]));
    }

    private async Task<HttpClient> SecretaireAsync(HttpClient directeur, Guid siteId, string email)
    {
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);
        return await api.ClientConnecteAsync(email, "Secretaire2026!");
    }
}
