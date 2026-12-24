using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>Les sessions de bout en bout : créneau, examen, dernière place, passage du matin au soir.</summary>
public sealed class SessionsTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private async Task<(Guid SiteId, Guid LangueId, HttpClient Directeur, HttpClient Secretaire)> PreparerAsync()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid siteId = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa sessions {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid langueId = (await directeur.PosterAsync(
            "/api/langues",
            new { nom = $"Allemand {n}", code = Outils.CodeLangue(), fraisInscription = 10_000, niveaux = new[] { new { niveau = "A1", dureeSemaines = 6 } }, sites = new[] { siteId } },
            HttpStatusCode.Created)).EnGuid();
        await directeur.PosterAsync("/api/tarifs", new { langueId, siteId, niveau = "A1", prix = 60_000 }, HttpStatusCode.Created);
        string email = $"secretaire.sessions{n}@shwo.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId }, HttpStatusCode.Created);
        return (siteId, langueId, directeur, await api.ClientConnecteAsync(email, "Secretaire2026!"));
    }

    private static async Task<Guid> ApprenantAsync(HttpClient secretaire, Guid siteId, string prenom) =>
        (await secretaire.PosterAsync(
            "/api/apprenants",
            new { nom = "Mbarga", prenom, telephone = "677 12 34 56", langueInterface = "Francais", siteId, profil = Outils.Profil() },
            HttpStatusCode.Created)).Champ("apprenantId");

    [Fact]
    public async Task Le_directeur_regle_le_calendrier_et_la_session_montre_ses_jours_fermes()
    {
        (Guid siteId, Guid langueId, HttpClient directeur, HttpClient secretaire) = await PreparerAsync();
        DateOnly demain = Outils.AujourdHui.AddDays(1);
        object conges = new { nom = "Congés", debut = demain };
        await secretaire.PosterAsync("/api/jours-fermes", conges, HttpStatusCode.Forbidden);
        await directeur.PosterAsync("/api/jours-fermes", new { nom = "Congés", debut = demain, fin = demain.AddDays(-1) }, HttpStatusCode.BadRequest);
        await directeur.PosterAsync("/api/jours-fermes/feries", new { annee = 27 }, HttpStatusCode.BadRequest);
        JsonElement feries = await directeur.PosterAsync("/api/jours-fermes/feries", new { annee = 2040 }, HttpStatusCode.OK);
        Assert.Equal(8, feries.GetArrayLength());
        Guid id = (await directeur.PosterAsync("/api/jours-fermes", conges, HttpStatusCode.Created)).Champ("id");
        Assert.Equal(9, (await secretaire.LireAsync("/api/jours-fermes")).GetArrayLength());

        Guid session = await secretaire.OuvrirSessionAsync(siteId, langueId, "A1");
        JsonElement fiche = (await secretaire.LireAsync($"/api/sessions/{session}")).GetProperty("session");
        Assert.Equal(id, Assert.Single(fiche.GetProperty("joursFermes").EnumerateArray()).Champ("id"));

        Assert.Equal(HttpStatusCode.Forbidden, (await secretaire.DeleteAsync($"/api/jours-fermes/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await directeur.DeleteAsync($"/api/jours-fermes/{id}")).StatusCode);
    }

    [Fact]
    public async Task Une_session_du_matin_se_remplit_puis_un_inscrit_passe_le_soir()
    {
        (Guid siteId, Guid langueId, HttpClient directeur, HttpClient secretaire) = await PreparerAsync();
        object matin = new { nom = $"Matin {siteId}", heureDebut = "08:00", heureFin = "10:30" };
        await secretaire.PosterAsync("/api/creneaux", matin, HttpStatusCode.Forbidden);
        Guid creneauId = (await directeur.PosterAsync("/api/creneaux", matin, HttpStatusCode.Created)).Champ("id");
        await directeur.PosterAsync("/api/creneaux", matin, HttpStatusCode.Conflict);

        DateOnly debut = Outils.AujourdHui;
        JsonElement session = await secretaire.PosterAsync(
            "/api/sessions",
            new { siteId, langueId, niveau = "A1", reglages = new { dateDebut = debut, places = 1, creneauId, jours = new[] { "Wednesday", "Monday" } } },
            HttpStatusCode.Created);
        Guid leMatin = session.Champ("id");
        Assert.Equal("08:00:00", session.GetProperty("creneau").GetProperty("heureDebut").GetString());
        Assert.Equal("Monday", session.GetProperty("jours")[0].GetString());
        Assert.Equal(60_000m, session.GetProperty("prix").GetDecimal());

        Guid aicha = await ApprenantAsync(secretaire, siteId, "Aïcha");
        Guid paul = await ApprenantAsync(secretaire, siteId, "Paul");
        Guid dossier = (await secretaire.PosterAsync("/api/inscriptions", new { apprenantId = aicha, sessionId = leMatin }, HttpStatusCode.Created)).EnGuid();
        await secretaire.PosterAsync("/api/inscriptions", new { apprenantId = paul, sessionId = leMatin }, HttpStatusCode.Conflict);

        // Aïcha passe le soir : la place du matin se libère pour Paul.
        Guid leSoir = await secretaire.OuvrirSessionAsync(siteId, langueId, "A1");
        JsonElement apres = await secretaire.PosterAsync($"/api/inscriptions/{dossier}/creneau", new { sessionId = leSoir }, HttpStatusCode.OK);
        Assert.Equal((leSoir, 70_000m), (apres.Champ("sessionId"), apres.GetProperty("resteAPayer").GetDecimal()));
        await secretaire.PosterAsync("/api/inscriptions", new { apprenantId = paul, sessionId = leMatin }, HttpStatusCode.Created);

        JsonElement fiche = await secretaire.LireAsync($"/api/sessions/{leMatin}");
        Assert.Equal("Paul", Assert.Single(fiche.GetProperty("inscrits").EnumerateArray()).GetProperty("prenom").GetString());

        // La session est repoussée d'une semaine : le dossier de Paul suit.
        await secretaire.ModifierAsync(
            $"/api/sessions/{leMatin}", new { dateDebut = debut.AddDays(7), dateFin = debut.AddDays(49), places = 1 }, HttpStatusCode.OK);
        Guid dossierDePaul = fiche.GetProperty("inscrits")[0].Champ("inscriptionId");
        JsonElement suivi = await secretaire.LireAsync($"/api/inscriptions/{dossierDePaul}");
        Assert.Equal(debut.AddDays(49).ToString("yyyy-MM-dd"), suivi.GetProperty("dateFinNiveau").GetString());

        await secretaire.PosterAsync($"/api/sessions/{leMatin}/fermeture", new { }, HttpStatusCode.OK);
        await secretaire.PosterAsync($"/api/sessions/{leMatin}/reouverture", new { }, HttpStatusCode.OK);
    }

    [Fact]
    public async Task Une_preparation_attend_le_prix_du_directeur_et_porte_le_nom_de_l_examen()
    {
        (Guid siteId, Guid langueId, HttpClient directeur, HttpClient secretaire) = await PreparerAsync();
        object goethe = new { nom = "Goethe-Zertifikat A1", organisme = "Goethe-Institut", langueId, niveau = "A1" };
        await secretaire.PosterAsync("/api/examens", goethe, HttpStatusCode.Forbidden);
        Guid examenId = (await directeur.PosterAsync("/api/examens", goethe, HttpStatusCode.Created)).Champ("id");
        Assert.Contains((await secretaire.LireAsync("/api/examens")).EnumerateArray(), e => e.Champ("id") == examenId);

        DateOnly debut = Outils.AujourdHui;
        object sansPrix = new { siteId, examenId, reglages = new { dateDebut = debut, dateFin = debut.AddDays(28) } };
        Guid sessionId = (await secretaire.PosterAsync("/api/sessions", sansPrix, HttpStatusCode.Created)).Champ("id");
        Guid aicha = await ApprenantAsync(secretaire, siteId, "Aïcha");
        await secretaire.PosterAsync("/api/inscriptions", new { apprenantId = aicha, sessionId }, HttpStatusCode.Conflict);

        object avecPrix = new { dateDebut = debut, dateFin = debut.AddDays(28), prix = 40_000 };
        await secretaire.ModifierAsync($"/api/sessions/{sessionId}", avecPrix, HttpStatusCode.Forbidden);
        await directeur.ModifierAsync($"/api/sessions/{sessionId}", avecPrix, HttpStatusCode.OK);
        Guid dossier = (await secretaire.PosterAsync("/api/inscriptions", new { apprenantId = aicha, sessionId }, HttpStatusCode.Created)).EnGuid();

        JsonElement fiche = await secretaire.LireAsync($"/api/inscriptions/{dossier}");
        Assert.Equal(("Goethe-Zertifikat A1", 40_000m), (fiche.GetProperty("examen").GetString(), fiche.GetProperty("totalDu").GetDecimal()));

        // Retiré du catalogue, l'examen ne se prépare plus ; la session en cours continue.
        await directeur.PosterAsync($"/api/examens/{examenId}/retrait", new { }, HttpStatusCode.OK);
        await secretaire.PosterAsync("/api/sessions", sansPrix, HttpStatusCode.Conflict);
        Assert.Single((await secretaire.LireAsync("/api/sessions")).EnumerateArray());
    }
}
