using System.Net;
using System.Net.Http.Json;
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
    public async Task La_secretaire_vend_un_manuel_a_un_inscrit_remet_le_recu_et_peut_annuler_la_vente()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa ventes {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid langueId = (await directeur.PosterAsync(
            "/api/langues",
            new { nom = $"Allemand {n}", code = Outils.CodeLangue(), fraisInscription = 10_000, niveaux = new[] { new { niveau = "A1", dureeSemaines = 12 } }, sites = new[] { siteId } },
            HttpStatusCode.Created)).EnGuid();
        await directeur.PosterAsync("/api/tarifs", new { langueId, siteId, niveau = "A1", prix = 60_000 }, HttpStatusCode.Created);
        string email = $"secretaire.ventes{n}@shwo.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");

        Guid documentId = (await directeur.PosterAsync(
            "/api/documents", new { titre = $"Menschen A1 {n}", langueId, niveau = "A1", prix = 15000 }, HttpStatusCode.Created)).Champ("id");
        await secretaire.PosterAsync($"/api/documents/{documentId}/stock", new { siteId, quantite = 3 }, HttpStatusCode.OK);

        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Ndongo", prenom = "Paul", telephone = "677 00 11 22", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid inscriptionId = (await secretaire.InscrireAsync(apprenantId, siteId, langueId, "A1")).EnGuid();
        JsonElement paiement = await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/paiements", new { montant = 10_000, mode = "Especes" }, HttpStatusCode.Created);

        // Trop d'exemplaires : refus, avec ce qu'il reste. Sans référence en Mobile Money : saisie invalide.
        await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/ventes", new { documentId, quantite = 4, mode = "Especes" }, HttpStatusCode.Conflict);
        await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/ventes", new { documentId, quantite = 1, mode = "OrangeMoney" }, HttpStatusCode.BadRequest);

        JsonElement vente = await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/ventes", new { documentId, quantite = 2, mode = "Especes" }, HttpStatusCode.Created);
        Assert.Equal((30_000m, 1), (vente.GetProperty("montant").GetDecimal(), vente.GetProperty("stockRestant").GetInt32()));
        // Un seul compteur de reçus dans le centre : la vente suit le paiement.
        long numeroPaiement = long.Parse(paiement.GetProperty("numeroRecu").GetString()![4..]);
        Assert.Equal($"REC-{numeroPaiement + 1:D6}", vente.GetProperty("numeroRecu").GetString());
        Guid venteId = vente.Champ("venteId");

        JsonElement recu = await secretaire.LireAsync($"/api/inscriptions/{inscriptionId}/ventes/{venteId}/recu");
        Assert.Equal(("Paul Ndongo", $"Menschen A1 {n}", 2), (recu.GetProperty("apprenant").GetString(), recu.GetProperty("document").GetString(), recu.GetProperty("quantite").GetInt32()));

        JsonElement fiche = await secretaire.LireAsync($"/api/inscriptions/{inscriptionId}");
        Assert.Equal(1, fiche.GetProperty("ventes").GetArrayLength());
        Assert.Equal(60_000m, fiche.GetProperty("resteAPayer").GetDecimal()); // la vente ne touche pas aux cours

        JsonElement encaissements = await secretaire.LireAsync($"/api/encaissements?siteId={siteId}");
        Assert.Equal(40_000m, encaissements.GetProperty("montantTotal").GetDecimal());

        JsonElement historique = await secretaire.LireAsync($"/api/documents/{documentId}/mouvements");
        Assert.Equal("Vente", historique[0].GetProperty("type").GetString());
        Assert.Equal(venteId, historique[0].Champ("venteId"));

        await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/ventes/{venteId}/annulation", new { motif = "" }, HttpStatusCode.BadRequest);
        JsonElement apresAnnulation = await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/ventes/{venteId}/annulation", new { motif = "Manuel rendu" }, HttpStatusCode.OK);
        Assert.True(apresAnnulation.GetProperty("ventes")[0].GetProperty("estAnnulee").GetBoolean());
        await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionId}/ventes/{venteId}/annulation", new { motif = "Encore" }, HttpStatusCode.Conflict);

        JsonElement document = (await secretaire.LireAsync("/api/documents")).EnumerateArray().Single(d => d.Champ("id") == documentId);
        Assert.Equal(3, document.GetProperty("stocks")[0].GetProperty("quantite").GetInt32());
    }

    [Fact]
    public async Task Un_livre_compris_se_remet_une_fois_sans_rien_encaisser_et_se_compte_a_part()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa livres {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid langueId = (await directeur.PosterAsync(
            "/api/langues", new { nom = $"Allemand livres {n}", code = Outils.CodeLangue(), sites = new[] { siteId } }, HttpStatusCode.Created)).EnGuid();
        await directeur.PosterAsync("/api/tarifs", new { langueId, siteId, niveau = "A1", prix = 60_000 }, HttpStatusCode.Created);
        Guid documentId = (await directeur.PosterAsync(
            "/api/documents", new { titre = $"Menschen compris {n}", langueId, niveau = "A1", prix = 15000 }, HttpStatusCode.Created)).Champ("id");
        HttpResponseMessage reglage = await directeur.PutAsJsonAsync(
            $"/api/langues/{langueId}/niveaux", new { niveaux = new[] { new { niveau = "A1", dureeSemaines = 12, livresCompris = new[] { documentId } } } });
        Assert.Equal(HttpStatusCode.OK, reglage.StatusCode);

        Guid apprenantId = (await directeur.PosterAsync(
            "/api/apprenants",
            new { nom = "Ndongo", prenom = "Paul", telephone = "677 00 11 22", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid inscriptionId = (await directeur.InscrireAsync(apprenantId, siteId, langueId, "A1")).EnGuid();
        JsonElement fiche = await directeur.LireAsync($"/api/inscriptions/{inscriptionId}");
        Assert.Equal(60_000m, fiche.GetProperty("totalDu").GetDecimal());
        string remise = $"/api/inscriptions/{inscriptionId}/livres/{fiche.GetProperty("livresCompris")[0].Champ("id")}/remise";

        // Épuisé : l'inscription est faite, le livre attend. Dès qu'il arrive, il se remet, une seule fois.
        await directeur.PosterAsync(remise, new { }, HttpStatusCode.Conflict);
        await directeur.PosterAsync($"/api/documents/{documentId}/stock", new { siteId, quantite = 3 }, HttpStatusCode.OK);
        JsonElement remis = await directeur.PosterAsync(remise, new { }, HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.String, remis.GetProperty("livresCompris")[0].GetProperty("remisLe").ValueKind);
        Assert.Equal(0, remis.GetProperty("ventes").GetArrayLength());
        await directeur.PosterAsync(remise, new { }, HttpStatusCode.Conflict);

        JsonElement sorties = await directeur.LireAsync($"/api/documents/{documentId}/sorties");
        Assert.Equal((0, 1, 0), (sorties[0].GetProperty("vendus").GetInt32(), sorties[0].GetProperty("remis").GetInt32(), sorties[0].GetProperty("aRemettre").GetInt32()));
        Assert.Equal(0m, (await directeur.LireAsync($"/api/encaissements?siteId={siteId}")).GetProperty("montantTotal").GetDecimal());

        Assert.Equal(HttpStatusCode.OK, (await directeur.DeleteAsync(remise)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await directeur.DeleteAsync(remise)).StatusCode);
        JsonElement document = (await directeur.LireAsync("/api/documents")).EnumerateArray().Single(d => d.Champ("id") == documentId);
        Assert.Equal(3, document.GetProperty("stocks")[0].GetProperty("quantite").GetInt32());

        JsonElement journal = await directeur.LireAsync("/api/journal");
        Assert.Contains($"Livre « Menschen compris {n} » compris dans les frais : remis à Paul Ndongo", journal.GetRawText().Replace("\u00AB", "«").Replace("\u00BB", "»").Replace("\u00E0", "à"));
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
