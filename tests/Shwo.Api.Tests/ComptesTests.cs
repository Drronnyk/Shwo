using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// J14 : la gestion des comptes de bout en bout, et surtout la révocation des jetons :
/// un jeton encore valide dans le temps est refusé dès que les droits du compte changent.
/// </summary>
public sealed class ComptesTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    /// <summary>Un site neuf et une secrétaire connectée dans ce site.</summary>
    private async Task<(Guid SiteId, HttpClient Secretaire)> PreparerSiteEtSecretaireAsync()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();

        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Site comptes {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        string email = $"secretaire-comptes{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);

        return (siteId, await api.ClientConnecteAsync(email, "Secretaire2026!"));
    }

    [Fact]
    public async Task Un_compte_desactive_perd_l_acces_tout_de_suite_meme_avec_un_jeton_valide()
    {
        (Guid siteId, HttpClient secretaire) = await PreparerSiteEtSecretaireAsync();
        HttpClient directeur = await api.DirecteurAsync();
        await secretaire.LireAsync("/api/sites");

        JsonElement comptes = await directeur.LireAsync("/api/utilisateurs");
        Guid compteId = comptes.EnumerateArray()
            .Single(c => c.GetProperty("siteId").ValueKind != JsonValueKind.Null && c.Champ("siteId") == siteId)
            .Champ("id");

        JsonElement desactive = await directeur.PosterAsync($"/api/utilisateurs/{compteId}/desactivation", new { }, HttpStatusCode.OK);
        Assert.False(desactive.GetProperty("actif").GetBoolean());

        // Le jeton de la secrétaire n'a pas expiré, mais il est refusé dès la requête suivante.
        await secretaire.LireAsync("/api/sites", HttpStatusCode.Unauthorized);

        await directeur.PosterAsync($"/api/utilisateurs/{compteId}/reactivation", new { }, HttpStatusCode.OK);
        await secretaire.LireAsync("/api/sites", HttpStatusCode.Unauthorized); // il faut se reconnecter

        // Le directeur ne peut ni se désactiver ni toucher à son rôle, et la secrétaire ne gère pas les comptes.
        Guid directeurId = (await directeur.LireAsync("/api/auth/moi")).Champ("id");
        await directeur.PosterAsync($"/api/utilisateurs/{directeurId}/desactivation", new { }, HttpStatusCode.Conflict);
        await directeur.ModifierAsync($"/api/utilisateurs/{directeurId}/role", new { role = "Enseignant", siteId }, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Une_secretaire_mutee_ne_voit_plus_que_son_nouveau_site_apres_reconnexion()
    {
        (Guid ancienSite, _) = await PreparerSiteEtSecretaireAsync();
        (Guid nouveauSite, _) = await PreparerSiteEtSecretaireAsync();
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        string email = $"mutee{n}@tests.cm";
        Guid compteId = (await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId = ancienSite }, HttpStatusCode.Created)).EnGuid();

        await directeur.ModifierAsync($"/api/utilisateurs/{compteId}/role", new { role = "Secretaire", siteId = nouveauSite }, HttpStatusCode.OK);

        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");
        JsonElement sites = await secretaire.LireAsync("/api/sites");
        Assert.Equal(nouveauSite, Assert.Single(sites.EnumerateArray()).Champ("id"));
    }

    [Fact]
    public async Task Changer_son_mot_de_passe_donne_un_nouveau_jeton_et_coupe_l_ancien()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        string email = $"prof{n}@tests.cm";
        (Guid siteId, _) = await PreparerSiteEtSecretaireAsync();
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Enseignant2026!", role = "Enseignant", siteId }, HttpStatusCode.Created);
        HttpClient enseignant = await api.ClientConnecteAsync(email, "Enseignant2026!");

        await enseignant.PosterAsync(
            "/api/auth/mot-de-passe", new { ancienMotDePasse = "Faux12345678", nouveauMotDePasse = "Nouveau2026x!" }, HttpStatusCode.BadRequest);
        JsonElement jeton = await enseignant.PosterAsync(
            "/api/auth/mot-de-passe", new { ancienMotDePasse = "Enseignant2026!", nouveauMotDePasse = "Nouveau2026x!" }, HttpStatusCode.OK);

        await enseignant.LireAsync("/api/sites", HttpStatusCode.Unauthorized);
        enseignant.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", jeton.GetProperty("valeur").GetString());
        await enseignant.LireAsync("/api/sites");
        await api.ClientConnecteAsync(email, "Nouveau2026x!");
    }

    [Fact]
    public async Task Chacun_corrige_son_nom_et_sa_fiche_du_personnel_suit()
    {
        (_, HttpClient secretaire) = await PreparerSiteEtSecretaireAsync();

        await secretaire.ModifierAsync("/api/auth/moi", new { prenom = "", nom = "Ngo" }, HttpStatusCode.BadRequest);
        JsonElement jeton = await secretaire.ModifierAsync("/api/auth/moi", new { prenom = "Awa  Marie", nom = "Ngo" }, HttpStatusCode.OK);

        secretaire.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", jeton.GetProperty("valeur").GetString());
        JsonElement moi = await secretaire.LireAsync("/api/auth/moi");
        Assert.Equal("Awa Marie", moi.GetProperty("prenom").GetString());
        Assert.Equal("Awa Marie Ngo", moi.GetProperty("nom").GetString());
    }
}
