using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>Un livre vendu depuis l'onglet Documents à quelqu'un qui ne suit aucun cours, de bout en bout.</summary>
public sealed class VentesComptoirTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    [Fact]
    public async Task La_secretaire_enregistre_un_client_lui_vend_un_livre_remet_le_recu_et_peut_annuler()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        int n = Outils.Unique();
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = "Akwa", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        string email = $"secretaire.comptoir{n}@shwo.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");
        Guid documentId = (await directeur.PosterAsync("/api/documents", new { titre = "Dictionnaire", prix = 8_000 }, HttpStatusCode.Created)).Champ("id");
        await secretaire.PosterAsync($"/api/documents/{documentId}/stock", new { siteId, quantite = 3 }, HttpStatusCode.OK);

        object rose = new { nom = "Eto", prenom = "Rose", telephone = "699 88 77 66", siteId };
        await secretaire.PosterAsync("/api/ventes/clients", new { nom = "", prenom = "Rose", telephone = "699 88 77 66", siteId }, HttpStatusCode.BadRequest);
        JsonElement client = await secretaire.PosterAsync("/api/ventes/clients", rose, HttpStatusCode.Created);
        await secretaire.PosterAsync("/api/ventes/clients", rose, HttpStatusCode.Conflict);
        Guid clientId = client.Champ("id");
        JsonElement trouve = Assert.Single((await secretaire.LireAsync("/api/ventes/acheteurs?q=rose")).EnumerateArray());
        Assert.Equal((clientId, "Client"), (trouve.Champ("id"), trouve.GetProperty("type").GetString()));
        // Il rejoint la liste des apprenants, marqué « Client », sans compter parmi eux.
        JsonElement liste = await secretaire.LireAsync("/api/apprenants/liste?situation=Client");
        Assert.Equal((clientId, "Client"), (liste.GetProperty("apprenants")[0].Champ("id"), liste.GetProperty("apprenants")[0].GetProperty("situation").GetString()));
        Assert.Equal(0, liste.GetProperty("indicateurs").GetProperty("total").GetInt32());
        Assert.True((await secretaire.LireAsync($"/api/apprenants/{clientId}")).GetProperty("estClient").GetBoolean());

        object vente = new { siteId, documentId, apprenantId = clientId, quantite = 2, mode = "Especes" };
        await secretaire.PosterAsync("/api/ventes", new { siteId, documentId, quantite = 2, mode = "Especes" }, HttpStatusCode.BadRequest);
        await secretaire.PosterAsync("/api/ventes", new { siteId, documentId, apprenantId = clientId, quantite = 0, mode = "Especes" }, HttpStatusCode.BadRequest);
        JsonElement vendu = await secretaire.PosterAsync("/api/ventes", vente, HttpStatusCode.Created);
        Assert.Equal(("REC-000001", 1), (vendu.GetProperty("numeroRecu").GetString(), vendu.GetProperty("stockRestant").GetInt32()));
        await secretaire.PosterAsync("/api/ventes", vente, HttpStatusCode.Conflict);

        Guid venteId = vendu.Champ("venteId");
        JsonElement recu = await secretaire.LireAsync($"/api/ventes/{venteId}/recu");
        Assert.Equal(("Rose Eto", 16_000m), (recu.GetProperty("apprenant").GetString(), recu.GetProperty("montant").GetDecimal()));
        foreach ((string format, string type) in new[] { ("pdf", "application/pdf"), ("image", "image/png") })
        {
            HttpResponseMessage fichier = await secretaire.GetAsync($"/api/ventes/{venteId}/recu/{format}");
            Assert.Equal((HttpStatusCode.OK, type), (fichier.StatusCode, fichier.Content.Headers.ContentType!.MediaType));
        }

        JsonElement encaissements = await secretaire.LireAsync("/api/encaissements");
        JsonElement ligne = Assert.Single(encaissements.GetProperty("lignes").EnumerateArray());
        Assert.Equal((venteId, JsonValueKind.Null), (ligne.Champ("paiementId"), ligne.GetProperty("inscriptionId").ValueKind));
        Assert.Equal(2, (await secretaire.LireAsync($"/api/documents/{documentId}/sorties"))[0].GetProperty("vendus").GetInt32());

        // Un autre centre ne voit ni la vente ni le client.
        HttpClient voisin = await api.DirecteurAsync();
        await voisin.LireAsync($"/api/ventes/{venteId}/recu", HttpStatusCode.NotFound);
        Assert.Empty((await voisin.LireAsync("/api/ventes/acheteurs?q=699887766")).EnumerateArray());

        JsonElement annulee = await secretaire.PosterAsync($"/api/ventes/{venteId}/annulation", new { motif = "Livre rendu" }, HttpStatusCode.OK);
        Assert.True(annulee.GetProperty("estAnnulee").GetBoolean());
        await secretaire.PosterAsync($"/api/ventes/{venteId}/annulation", new { motif = "Encore" }, HttpStatusCode.Conflict);
        Assert.Equal(0m, (await secretaire.LireAsync("/api/encaissements")).GetProperty("montantTotal").GetDecimal());

        string[] journal = [.. (await directeur.LireAsync("/api/journal?categorie=Argent")).GetProperty("entrees").EnumerateArray()
            .Select(e => e.GetProperty("texte").GetString()!.Replace('\u00a0', ' '))];
        Assert.Equal("Vente REC-000001 annulée : 2 × « Dictionnaire » à Rose Eto, 16 000 FCFA. Motif : Livre rendu", journal[0]);
        Assert.Equal("Vente REC-000001 : 2 × « Dictionnaire » à Rose Eto, 16 000 FCFA, espèces", journal[1]);
    }
}
