using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// L'onglet Sites, de bout en bout : informations d'un site (coordonnées, responsable, horaires), aperçu,
/// fermeture et réouverture. Le directeur seul gère les sites.
/// </summary>
public sealed class SitesTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private static readonly object[] Semaine =
    [
        new { jour = "Monday", ouverture = "08:00:00", fermeture = "18:00:00" },
        new { jour = "Saturday", ouverture = "08:00:00", fermeture = "13:00:00" },
    ];

    [Fact]
    public async Task Le_directeur_cree_puis_complete_un_site_avec_son_responsable_et_ses_horaires()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid site = (await directeur.PosterAsync(
            "/api/sites",
            new { nom = $"Bonapriso {n}", ville = "Douala", adresse = "Rue Njo-Njo", telephone = "233 42 00 00", horaires = Semaine },
            HttpStatusCode.Created)).EnGuid();
        Guid esther = (await directeur.PosterAsync(
            "/api/personnel",
            new { nom = "Ngo", prenom = "Esther", telephone = "677000111", role = "Secretaire", siteId = site, languesEnseignees = Array.Empty<Guid>(), dossier = Outils.Dossier() },
            HttpStatusCode.Created)).Champ("id");

        JsonElement modifie = await directeur.ModifierAsync(
            $"/api/sites/{site}",
            new { nom = $"Bonapriso {n}", ville = "Douala", adresse = "Rue Njo-Njo", telephone = "233 42 00 00", responsableId = esther, horaires = Semaine },
            HttpStatusCode.OK);

        Assert.Equal(esther, modifie.Champ("responsableId"));
        Assert.Equal("+237233420000", modifie.GetProperty("telephone").GetString());
        Assert.Equal(["Monday", "Saturday"], modifie.GetProperty("horaires").EnumerateArray().Select(h => h.GetProperty("jour").GetString()));
        Assert.True(modifie.GetProperty("actif").GetBoolean());

        JsonElement liste = await directeur.LireAsync("/api/sites");
        Assert.Equal("Rue Njo-Njo", liste.EnumerateArray().Single(s => s.Champ("id") == site).GetProperty("adresse").GetString());

        JsonElement apercu = (await directeur.LireAsync("/api/sites/apercu")).EnumerateArray().Single(a => a.Champ("siteId") == site);
        Assert.Equal((1, "Esther Ngo"), (apercu.GetProperty("secretaires").GetInt32(), apercu.GetProperty("responsable").GetString()));
    }

    [Fact]
    public async Task Des_horaires_a_l_envers_sont_refuses_avec_un_message_clair()
    {
        HttpClient directeur = await api.DirecteurAsync();

        JsonElement refus = await directeur.PosterAsync(
            "/api/sites",
            new { nom = $"Deido {Outils.Unique()}", ville = "Douala", horaires = new[] { new { jour = "Friday", ouverture = "18:00:00", fermeture = "08:00:00" } } },
            HttpStatusCode.BadRequest);

        Assert.Contains("vendredi", refus.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Un_site_ferme_refuse_un_nouvel_apprenant_puis_le_reaccepte_une_fois_rouvert()
    {
        HttpClient directeur = await api.DirecteurAsync();
        // Un autre site reste ouvert : le centre ne peut pas fermer son dernier site.
        await directeur.PosterAsync("/api/sites", new { nom = $"Ouvert {Outils.Unique()}", ville = "Douala" }, HttpStatusCode.Created);
        Guid site = (await directeur.PosterAsync(
            "/api/sites", new { nom = $"Bastos {Outils.Unique()}", ville = "Yaoundé" }, HttpStatusCode.Created)).EnGuid();
        object apprenant = new { nom = "Eto", prenom = "Paul", telephone = "699 00 11 22", langueInterface = "Francais", siteId = site, profil = Outils.Profil() };

        JsonElement ferme = await directeur.PosterAsync($"/api/sites/{site}/fermeture", new { }, HttpStatusCode.OK);
        Assert.False(ferme.GetProperty("actif").GetBoolean());

        JsonElement refus = await directeur.PosterAsync("/api/apprenants", apprenant, HttpStatusCode.Conflict);
        Assert.Contains("est fermé", refus.GetProperty("detail").GetString());

        await directeur.PosterAsync($"/api/sites/{site}/reouverture", new { }, HttpStatusCode.OK);
        await directeur.PosterAsync("/api/apprenants", apprenant, HttpStatusCode.Created);
    }

    [Fact]
    public async Task Le_dernier_site_ouvert_ne_se_ferme_pas()
    {
        HttpClient directeur = await api.DirecteurDUnAutreCentreAsync();
        Guid seul = (await directeur.PosterAsync("/api/sites", new { nom = "Seul", ville = "Kribi" }, HttpStatusCode.Created)).EnGuid();

        await directeur.PosterAsync($"/api/sites/{seul}/fermeture", new { }, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Une_secretaire_ne_gere_pas_les_sites()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid site = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        string email = $"secretaire-sites-{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId = site }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");

        await secretaire.LireAsync("/api/sites/apercu", HttpStatusCode.Forbidden);
        await secretaire.PosterAsync($"/api/sites/{site}/fermeture", new { }, HttpStatusCode.Forbidden);
    }
}
