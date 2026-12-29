using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>L'onglet Paramètres de bout en bout : le directeur règle son centre et son logo, la secrétaire les lit.</summary>
public sealed class ParametresCentreTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    // L'en-tête d'un vrai PNG de 500 × 500 pixels (bloc IHDR), la taille minimale d'un logo.
    private static readonly byte[] Png =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52, 0, 0, 0x01, 0xF4, 0, 0, 0x01, 0xF4, 8, 6, 0, 0, 0];

    private static MultipartFormDataContent Formulaire(byte[] octets, string nom, string type)
    {
        ByteArrayContent fichier = new(octets);
        fichier.Headers.ContentType = new MediaTypeHeaderValue(type);
        return new MultipartFormDataContent { { fichier, "fichier", nom } };
    }

    private async Task<HttpClient> SecretaireAsync(HttpClient directeur)
    {
        int n = Outils.Unique();
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Site param {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        string email = $"secretaire-param{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);
        return await api.ClientConnecteAsync(email, "Secretaire2026!");
    }

    [Fact]
    public async Task Le_directeur_modifie_son_centre_et_la_secretaire_le_lit_sans_pouvoir_le_changer()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        HttpClient secretaire = await SecretaireAsync(directeur);

        JsonElement modifie = await directeur.ModifierAsync(
            "/api/centre",
            new { nom = "Goethe Douala", adresse = "Rue Joss", telephone = "677 12 34 56", email = "contact@goethe.cm", mentionsRecu = "Merci." },
            HttpStatusCode.OK);
        Assert.Equal("+237677123456", modifie.GetProperty("telephone").GetString());

        JsonElement lu = await secretaire.LireAsync("/api/centre");
        Assert.Equal("Goethe Douala", lu.GetProperty("nom").GetString());
        Assert.Equal("Merci.", lu.GetProperty("mentionsRecu").GetString());

        await secretaire.ModifierAsync("/api/centre", new { nom = "Piraté" }, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Le_directeur_active_les_moyens_de_paiement_et_la_secretaire_les_lit()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        HttpClient secretaire = await SecretaireAsync(directeur);

        Assert.Equal(4, (await secretaire.LireAsync("/api/centre")).GetProperty("modesPaiement").GetArrayLength());

        await directeur.ModifierAsync("/api/centre/modes-paiement", new { modes = new[] { "Especes", "VirementBancaire" } }, HttpStatusCode.OK);
        JsonElement lu = await secretaire.LireAsync("/api/centre");
        Assert.Equal(["Especes", "VirementBancaire"], lu.GetProperty("modesPaiement").EnumerateArray().Select(m => m.GetString()));

        await directeur.ModifierAsync("/api/centre/modes-paiement", new { modes = Array.Empty<string>() }, HttpStatusCode.BadRequest);
        await directeur.ModifierAsync("/api/centre/modes-paiement", new { }, HttpStatusCode.BadRequest);
        await secretaire.ModifierAsync("/api/centre/modes-paiement", new { modes = new[] { "Especes" } }, HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Le_directeur_voit_l_apercu_des_styles_de_recu_puis_en_choisit_un()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        HttpClient secretaire = await SecretaireAsync(directeur);
        object apercu = new { style = "Moderne", mentionsRecu = "Merci." };

        HttpResponseMessage image = await directeur.PostAsJsonAsync("/api/centre/recu/apercu", apercu);
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.Forbidden, (await secretaire.PostAsJsonAsync("/api/centre/recu/apercu", apercu)).StatusCode);

        await directeur.ModifierAsync("/api/centre/recu/style", new { style = "Moderne" }, HttpStatusCode.OK);
        await secretaire.ModifierAsync("/api/centre/recu/style", new { style = "Compact" }, HttpStatusCode.Forbidden);
        Assert.Equal("Moderne", (await secretaire.LireAsync("/api/centre")).GetProperty("styleRecu").GetString());
    }

    [Fact]
    public async Task Les_mentions_legales_sont_enregistrees_par_le_directeur_seul_et_survivent_a_l_identite()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        HttpClient secretaire = await SecretaireAsync(directeur);
        object mentions = new { numeroAgrement = "123/MINEFOP", numeroContribuable = "M012345678901A" };

        await secretaire.ModifierAsync("/api/centre/mentions-legales", mentions, HttpStatusCode.Forbidden);
        await directeur.ModifierAsync("/api/centre/mentions-legales", mentions, HttpStatusCode.OK);
        await directeur.ModifierAsync("/api/centre", new { nom = "Goethe Douala" }, HttpStatusCode.OK);

        JsonElement lu = await secretaire.LireAsync("/api/centre");
        Assert.Equal("123/MINEFOP", lu.GetProperty("numeroAgrement").GetString());
        Assert.Equal("M012345678901A", lu.GetProperty("numeroContribuable").GetString());
    }

    [Fact]
    public async Task Le_logo_s_importe_se_lit_et_se_retire()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        await directeur.LireAsync("/api/centre/logo", HttpStatusCode.NotFound);

        HttpResponseMessage import = await directeur.PutAsync("/api/centre/logo", Formulaire(Png, "logo.png", "image/png"));
        Assert.Equal(HttpStatusCode.OK, import.StatusCode);

        HttpResponseMessage image = await directeur.GetAsync("/api/centre/logo");
        Assert.Equal("image/png", image.Content.Headers.ContentType!.MediaType);
        Assert.Equal(Png, await image.Content.ReadAsByteArrayAsync());

        JsonElement centre = await directeur.LireAsync("/api/centre");
        Assert.True(centre.GetProperty("aLogo").GetBoolean());

        HttpResponseMessage retrait = await directeur.DeleteAsync("/api/centre/logo");
        Assert.Equal(HttpStatusCode.OK, retrait.StatusCode);
        await directeur.LireAsync("/api/centre/logo", HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_pas_une_image_est_refuse_meme_nomme_png()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();

        HttpResponseMessage import = await directeur.PutAsync(
            "/api/centre/logo", Formulaire([.. "%PDF-1.7"u8], "logo.png", "image/png"));

        Assert.Equal(HttpStatusCode.BadRequest, import.StatusCode);
    }

    [Fact]
    public async Task Un_logo_de_moins_de_500_pixels_de_cote_est_refuse_en_400()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        byte[] petit = [.. Png];
        petit[22] = 0;
        petit[23] = 0xC8; // Hauteur : 200 pixels.

        HttpResponseMessage import = await directeur.PutAsync("/api/centre/logo", Formulaire(petit, "logo.png", "image/png"));

        Assert.Equal(HttpStatusCode.BadRequest, import.StatusCode);
        Assert.Contains("500 × 500 pixels", await import.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Le_logo_d_un_centre_n_est_jamais_servi_a_un_autre()
    {
        HttpClient directeurA = await api.DirecteurDUnAutreCentreAsync();
        HttpClient directeurB = await api.DirecteurDUnAutreCentreAsync();
        await directeurA.PutAsync("/api/centre/logo", Formulaire(Png, "logo.png", "image/png"));

        await directeurB.LireAsync("/api/centre/logo", HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Le_directeur_d_un_centre_client_regle_le_sien_sans_toucher_a_celui_des_autres()
    {
        HttpClient directeurA = await api.DirecteurDUnAutreCentreAsync();
        HttpClient directeurB = await api.DirecteurDUnAutreCentreAsync();
        Guid creneauA = (await directeurA.PosterAsync(
            "/api/creneaux", new { nom = "Matin A", heureDebut = "08:00", heureFin = "10:00" }, HttpStatusCode.Created)).Champ("id");
        Guid fermetureA = (await directeurA.PosterAsync(
            "/api/jours-fermes", new { nom = "Congés A", debut = "2027-08-01", fin = "2027-08-15" }, HttpStatusCode.Created)).Champ("id");
        string centreA = (await directeurA.LireAsync("/api/centre")).GetRawText();

        // Le directeur B règle son centre…
        await directeurB.ModifierAsync("/api/centre", new { nom = "Centre B" }, HttpStatusCode.OK);
        await directeurB.ModifierAsync("/api/centre/modes-paiement", new { modes = new[] { "Especes" } }, HttpStatusCode.OK);
        await directeurB.ModifierAsync("/api/centre/relances/message", new { message = "Bonjour {prénom}" }, HttpStatusCode.OK);
        await directeurB.PosterAsync("/api/creneaux", new { nom = "Matin B", heureDebut = "08:00", heureFin = "10:00" }, HttpStatusCode.Created);

        // … et ne voit ni ne change rien de celui de A.
        Assert.Equal("Matin B", Assert.Single((await directeurB.LireAsync("/api/creneaux")).EnumerateArray()).GetProperty("nom").GetString());
        Assert.Empty((await directeurB.LireAsync("/api/jours-fermes")).EnumerateArray());
        await directeurB.PosterAsync($"/api/creneaux/{creneauA}/retrait", new { }, HttpStatusCode.NotFound);
        Assert.Equal(HttpStatusCode.NotFound, (await directeurB.DeleteAsync($"/api/jours-fermes/{fermetureA}")).StatusCode);
        Assert.DoesNotContain("Congés A", (await directeurB.LireAsync("/api/journal")).GetRawText());
        Assert.Equal(centreA, (await directeurA.LireAsync("/api/centre")).GetRawText());
        Assert.Equal("Centre B", (await directeurB.LireAsync("/api/centre")).GetProperty("nom").GetString());
    }

    [Fact]
    public async Task Les_etapes_de_demarrage_avancent_avec_le_centre_et_ne_sont_montrees_qu_a_la_direction()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        JsonElement auDepart = await directeur.LireAsync("/api/centre/demarrage");
        Assert.False(auDepart.GetProperty("site").GetBoolean());
        Assert.False(auDepart.GetProperty("equipe").GetBoolean());

        HttpClient secretaire = await SecretaireAsync(directeur);
        await directeur.PosterAsync("/api/creneaux", new { nom = "Matin", heureDebut = "08:00", heureFin = "10:00" }, HttpStatusCode.Created);

        JsonElement ensuite = await directeur.LireAsync("/api/centre/demarrage");
        Assert.True(ensuite.GetProperty("site").GetBoolean());
        Assert.True(ensuite.GetProperty("creneaux").GetBoolean());
        Assert.False(ensuite.GetProperty("languesEtPrix").GetBoolean());
        Assert.False(ensuite.GetProperty("session").GetBoolean());
        await secretaire.LireAsync("/api/centre/demarrage", HttpStatusCode.Forbidden);
    }
}
