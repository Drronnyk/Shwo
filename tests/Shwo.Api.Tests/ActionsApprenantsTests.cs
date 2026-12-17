using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// Le menu « ⋮ » de la liste des apprenants, de bout en bout : la secrétaire modifie la fiche,
/// seul le directeur archive, et un apprenant archivé sort de la liste.
/// </summary>
public sealed class ActionsApprenantsTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    [Fact]
    public async Task La_secretaire_modifie_la_fiche_et_seul_le_directeur_archive()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Site actions {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        string email = $"secretaire-actions{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");

        Guid apprenantId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Mbarga", prenom = "Aïcha", telephone = "677123456", langueInterface = "Francais", siteId },
            HttpStatusCode.Created)).Champ("apprenantId");

        JsonElement modifie = await secretaire.ModifierAsync(
            $"/api/apprenants/{apprenantId}",
            new { nom = "Mbarga Ndzi", prenom = "Aïcha", telephone = "699 00 11 22", email = "aicha@exemple.cm", langueInterface = "Anglais" },
            HttpStatusCode.OK);
        Assert.Equal("Mbarga Ndzi", modifie.GetProperty("nom").GetString());
        Assert.Equal("Anglais", modifie.GetProperty("langueInterface").GetString());

        // Une saisie invalide est refusée par le domaine, avec un message lisible.
        await secretaire.ModifierAsync(
            $"/api/apprenants/{apprenantId}",
            new { nom = "Mbarga", prenom = "Aïcha", telephone = "123", langueInterface = "Francais" },
            HttpStatusCode.BadRequest);

        // La poubelle est réservée au directeur.
        await secretaire.PosterAsync($"/api/apprenants/{apprenantId}/archivage", new { }, HttpStatusCode.Forbidden);
        await directeur.PosterAsync($"/api/apprenants/{apprenantId}/archivage", new { }, HttpStatusCode.OK);

        JsonElement liste = await secretaire.LireAsync($"/api/apprenants/liste?siteId={siteId}");
        Assert.Equal(0, liste.GetProperty("totalFiltre").GetInt32());

        // Archivé : plus modifiable, ni archivable une seconde fois, mais sa fiche reste lisible.
        await secretaire.ModifierAsync(
            $"/api/apprenants/{apprenantId}",
            new { nom = "Mbarga", prenom = "Aïcha", telephone = "677123456", langueInterface = "Francais" },
            HttpStatusCode.NotFound);
        await directeur.PosterAsync($"/api/apprenants/{apprenantId}/archivage", new { }, HttpStatusCode.NotFound);
        await secretaire.LireAsync($"/api/apprenants/{apprenantId}");
    }
}
