using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// Une même adresse dans deux centres : permise pour le personnel et les apprenants, refusée pour un directeur.
/// À la connexion, chaque compte n'ouvre que son centre.
/// </summary>
public sealed class MemeAdresseDeuxCentresTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private const string MotDePasse = "Enseignant2026!";

    private sealed record Centre(HttpClient Directeur, Guid SiteId);

    private async Task<Centre> CentreAsync()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        Guid site = (await directeur.PosterAsync("/api/sites", new { nom = "Akwa", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        return new Centre(directeur, site);
    }

    private static Task<JsonElement> CreerAsync(
        Centre centre, string email, string motDePasse, string role = "Enseignant", HttpStatusCode attendu = HttpStatusCode.Created) =>
        centre.Directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse, role, siteId = role == "Directeur" ? (Guid?)null : centre.SiteId }, attendu);

    private static async Task<JsonElement> CompteAsync(Centre centre, string email) =>
        (await centre.Directeur.LireAsync("/api/utilisateurs")).EnumerateArray().Single(c => c.GetProperty("email").GetString() == email);

    private static async Task<Guid> CentreIdAsync(Centre centre) =>
        (await centre.Directeur.LireAsync("/api/auth/moi")).Champ("centreId");

    private static string Email() => $"vacataire-{Guid.NewGuid():N}@tests.cm";

    private async Task<(HttpStatusCode Statut, JsonElement Corps)> ConnexionAsync(string email, string motDePasse, Guid? centreId = null)
    {
        HttpResponseMessage reponse = await api.CreateClient()
            .PostAsJsonAsync("/api/auth/connexion", new { email, motDePasse, centreId });
        return (reponse.StatusCode, await reponse.Content.ReadFromJsonAsync<JsonElement>());
    }

    private async Task<Guid> CentreOuvertAsync(string email, string motDePasse, Guid? centreId = null)
    {
        (HttpStatusCode statut, JsonElement jeton) = await ConnexionAsync(email, motDePasse, centreId);
        Assert.Equal(HttpStatusCode.OK, statut);
        HttpClient client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", jeton.GetProperty("valeur").GetString());
        return (await client.LireAsync("/api/auth/moi")).Champ("centreId");
    }

    [Fact]
    public async Task Qui_a_quitte_un_centre_entre_directement_dans_le_nouveau()
    {
        Centre ancien = await CentreAsync();
        Centre nouveau = await CentreAsync();
        string email = Email();
        await CreerAsync(ancien, email, MotDePasse);
        await ancien.Directeur.PosterAsync(
            $"/api/utilisateurs/{(await CompteAsync(ancien, email)).Champ("id")}/desactivation", new { }, HttpStatusCode.OK);

        await CreerAsync(nouveau, email, MotDePasse);

        Assert.Equal(await CentreIdAsync(nouveau), await CentreOuvertAsync(email, MotDePasse));
        Assert.False((await CompteAsync(ancien, email)).GetProperty("actif").GetBoolean());
    }

    [Fact]
    public async Task Deux_mots_de_passe_differents_ouvrent_chacun_leur_centre_sans_rien_demander()
    {
        Centre un = await CentreAsync();
        Centre deux = await CentreAsync();
        string email = Email();
        await CreerAsync(un, email, MotDePasse);
        await CreerAsync(deux, email, "Autre-centre2026!");

        // Plus de 5 fois : travailler dans un centre ne bloque pas le compte de l'autre.
        for (int i = 0; i < 6; i++)
        {
            Assert.Equal(await CentreIdAsync(un), await CentreOuvertAsync(email, MotDePasse));
        }

        Assert.Equal(await CentreIdAsync(deux), await CentreOuvertAsync(email, "Autre-centre2026!"));
    }

    [Fact]
    public async Task Le_meme_mot_de_passe_dans_deux_centres_demande_lequel_ouvrir()
    {
        Centre un = await CentreAsync();
        Centre deux = await CentreAsync();
        string email = Email();
        await CreerAsync(un, email, MotDePasse);
        await CreerAsync(deux, email, MotDePasse);

        (HttpStatusCode statut, JsonElement corps) = await ConnexionAsync(email, MotDePasse);
        Assert.Equal(HttpStatusCode.Conflict, statut);
        Assert.Equal("choix-du-centre", corps.GetProperty("title").GetString());
        Assert.Equal(
            new[] { await CentreIdAsync(un), await CentreIdAsync(deux) }.Order(),
            corps.GetProperty("centres").EnumerateArray().Select(c => c.Champ("id")).Order());

        Assert.Equal(await CentreIdAsync(deux), await CentreOuvertAsync(email, MotDePasse, await CentreIdAsync(deux)));

        // Sans le bon mot de passe, rien ne dit que l'adresse existe, ni où.
        Assert.Equal(HttpStatusCode.Unauthorized, (await ConnexionAsync(email, "Faux-2026!!")).Statut);
        Assert.Equal(HttpStatusCode.Unauthorized, (await ConnexionAsync(email, MotDePasse, Guid.NewGuid())).Statut);
    }

    [Fact]
    public async Task Un_directeur_ne_devine_pas_le_mot_de_passe_d_un_autre_centre_en_changeant_celui_du_sien()
    {
        Centre victime = await CentreAsync();
        Centre curieux = await CentreAsync();
        string email = Email();
        await CreerAsync(victime, email, MotDePasse);
        await CreerAsync(curieux, email, "Essai-numero-0!");
        Guid compte = (await CompteAsync(curieux, email)).Champ("id");

        for (int i = 1; i <= 5; i++)
        {
            await DonnerAsync($"Essai-numero-{i}!");
            Assert.Equal(await CentreIdAsync(curieux), await CentreOuvertAsync(email, $"Essai-numero-{i}!"));
        }

        // Même avec le bon mot de passe, l'autre compte est bloqué : la réponse ne trahit rien.
        await DonnerAsync(MotDePasse);
        Assert.Equal(await CentreIdAsync(curieux), await CentreOuvertAsync(email, MotDePasse));

        Task<JsonElement> DonnerAsync(string motDePasse) => curieux.Directeur.PosterAsync(
            $"/api/utilisateurs/{compte}/mot-de-passe", new { nouveauMotDePasse = motDePasse }, HttpStatusCode.OK);
    }

    [Fact]
    public async Task L_adresse_d_un_directeur_ne_sert_qu_a_lui_sur_tout_shwo()
    {
        Centre un = await CentreAsync();
        Centre deux = await CentreAsync();

        string directeur = Email();
        await CreerAsync(un, directeur, MotDePasse, "Directeur");
        await CreerAsync(deux, directeur, MotDePasse, attendu: HttpStatusCode.Conflict);

        string enseignant = Email();
        await CreerAsync(un, enseignant, MotDePasse);
        await CreerAsync(deux, enseignant, MotDePasse, "Directeur", HttpStatusCode.Conflict);

        await CreerAsync(deux, enseignant, MotDePasse);
        JsonElement refus = await deux.Directeur.ModifierAsync(
            $"/api/utilisateurs/{(await CompteAsync(deux, enseignant)).Champ("id")}/role", new { role = "Directeur" }, HttpStatusCode.Conflict);
        Assert.Contains("ne sert qu'à lui", refus.GetProperty("detail").GetString());
    }
}
