using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// US-12 de bout en bout : la secrétaire ouvre un compte à l'apprenant, qui consulte son dossier
/// et seulement le sien.
/// </summary>
public sealed class EspaceApprenantTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    [Fact]
    public async Task L_apprenant_consulte_son_dossier_et_rien_d_autre()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();

        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Espace {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid langueId = (await directeur.PosterAsync(
            "/api/langues",
            new { nom = "Anglais", code = Outils.CodeLangue(), niveaux = new[] { new { niveau = "A2", dureeSemaines = 12 } } },
            HttpStatusCode.Created)).EnGuid();
        await directeur.ModifierAsync("/api/parametres/frais-inscription", new { fraisInscription = 5_000 }, HttpStatusCode.OK);
        await directeur.ModifierAsync($"/api/langues/{langueId}/sites/{siteId}", new { }, HttpStatusCode.OK);
        await directeur.PosterAsync("/api/tarifs", new { langueId, siteId, niveau = "A2", mensualite = 20_000 }, HttpStatusCode.Created);
        string emailSecretaire = $"secretaire-espace{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email = emailSecretaire, motDePasse = "Secretaire2026", role = "Secretaire", siteId }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(emailSecretaire, "Secretaire2026");

        // Deux apprenants du même site, chacun avec une inscription et un paiement.
        string emailAicha = $"aicha{n}@mail.cm";
        Guid aichaId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Mbarga", prenom = "Aïcha", telephone = "677 55 66 77", email = emailAicha, langueInterface = "Francais", siteId },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid paulId = (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Ngo", prenom = "Paul", telephone = "699 55 66 77", langueInterface = "Anglais", siteId },
            HttpStatusCode.Created)).Champ("apprenantId");
        Guid inscriptionAicha = (await secretaire.PosterAsync("/api/inscriptions", new { apprenantId = aichaId, langueId, niveau = "A2" }, HttpStatusCode.Created)).EnGuid();
        Guid inscriptionPaul = (await secretaire.PosterAsync("/api/inscriptions", new { apprenantId = paulId, langueId, niveau = "A2" }, HttpStatusCode.Created)).EnGuid();
        Guid paiementAicha = (await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionAicha}/paiements", new { montant = 10_000, mode = "Especes" }, HttpStatusCode.Created)).Champ("paiementId");
        Guid paiementPaul = (await secretaire.PosterAsync(
            $"/api/inscriptions/{inscriptionPaul}/paiements", new { montant = 25_000, mode = "Especes" }, HttpStatusCode.Created)).Champ("paiementId");

        // La secrétaire ouvre le compte d'Aïcha, avec l'e-mail de sa fiche.
        await secretaire.PosterAsync($"/api/apprenants/{aichaId}/compte", new { motDePasse = "Apprenant2026" }, HttpStatusCode.Created);
        await secretaire.PosterAsync($"/api/apprenants/{aichaId}/compte", new { motDePasse = "Apprenant2026" }, HttpStatusCode.Conflict);
        await secretaire.PosterAsync($"/api/apprenants/{paulId}/compte", new { motDePasse = "Apprenant2026" }, HttpStatusCode.BadRequest);

        HttpClient aicha = await api.ClientConnecteAsync(emailAicha, "Apprenant2026");

        JsonElement moi = await aicha.LireAsync("/api/auth/moi");
        Assert.Equal("Apprenant", moi.GetProperty("role").GetString());
        Assert.Equal(aichaId, moi.Champ("apprenantId"));

        Assert.Equal("Aïcha", (await aicha.LireAsync("/api/moi")).GetProperty("prenom").GetString());
        JsonElement inscriptions = await aicha.LireAsync("/api/moi/inscriptions");
        JsonElement resume = Assert.Single(inscriptions.EnumerateArray());
        Assert.Equal(15_000, resume.GetProperty("resteAPayer").GetDecimal());
        JsonElement dossier = await aicha.LireAsync($"/api/moi/inscriptions/{inscriptionAicha}");
        Assert.Single(dossier.GetProperty("paiements").EnumerateArray());
        await aicha.LireAsync($"/api/moi/inscriptions/{inscriptionAicha}/paiements/{paiementAicha}/recu");

        // Le dossier de Paul, du même site, n'existe pas pour Aïcha.
        await aicha.LireAsync($"/api/moi/inscriptions/{inscriptionPaul}", HttpStatusCode.NotFound);
        await aicha.LireAsync($"/api/moi/inscriptions/{inscriptionPaul}/paiements/{paiementPaul}/recu", HttpStatusCode.NotFound);

        // Les routes du personnel lui sont fermées, et l'espace apprenant est fermé au personnel.
        await aicha.LireAsync($"/api/inscriptions/{inscriptionAicha}", HttpStatusCode.Forbidden);
        await aicha.LireAsync($"/api/apprenants/{paulId}", HttpStatusCode.Forbidden);
        await aicha.LireAsync("/api/apprenants?texte=Ngo", HttpStatusCode.Forbidden);
        await aicha.LireAsync("/api/sites", HttpStatusCode.Forbidden);
        await aicha.LireAsync("/api/impayes", HttpStatusCode.Forbidden);
        await aicha.PosterAsync($"/api/inscriptions/{inscriptionAicha}/paiements", new { montant = 1_000, mode = "Especes" }, HttpStatusCode.Forbidden);
        await secretaire.LireAsync("/api/moi/inscriptions", HttpStatusCode.Forbidden);

        // Elle change son mot de passe provisoire, comme tout compte.
        await aicha.PosterAsync(
            "/api/auth/mot-de-passe", new { ancienMotDePasse = "Apprenant2026", nouveauMotDePasse = "MonSecret2027" }, HttpStatusCode.OK);
        await api.ClientConnecteAsync(emailAicha, "MonSecret2027");
    }
}
