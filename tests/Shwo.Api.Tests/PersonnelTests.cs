using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// L'onglet Personnel, de bout en bout : seul le directeur y accède ; il enregistre, modifie,
/// change le poste et désactive un membre.
/// </summary>
public sealed class PersonnelTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    [Fact]
    public async Task Le_directeur_gere_le_personnel_et_la_secretaire_n_y_a_pas_acces()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid akwa = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa personnel {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid bastos = (await directeur.PosterAsync("/api/sites", new { nom = $"Bastos personnel {n}", ville = "Yaoundé" }, HttpStatusCode.Created)).EnGuid();
        Guid anglais = (await directeur.PosterAsync("/api/langues", new { nom = "Anglais", code = Outils.CodeLangue() }, HttpStatusCode.Created)).EnGuid();

        JsonElement cree = await directeur.PosterAsync(
            "/api/personnel",
            new { nom = "Abena", prenom = "Jules", telephone = "+237 677 12 34 56", role = "Enseignant", siteId = akwa, languesEnseignees = new[] { anglais }, dossier = Outils.Dossier() },
            HttpStatusCode.Created);
        Guid id = cree.Champ("id");
        Assert.Equal("Enseignant", cree.GetProperty("role").GetString());
        Assert.True(cree.GetProperty("actif").GetBoolean());

        // Un enseignant sans langue : le domaine refuse, avec un message lisible.
        await directeur.PosterAsync(
            "/api/personnel",
            new { nom = "Fouda", prenom = "Anne", telephone = "677123456", role = "Enseignant", siteId = akwa, languesEnseignees = Array.Empty<Guid>(), dossier = Outils.Dossier() },
            HttpStatusCode.BadRequest);

        JsonElement modifie = await directeur.ModifierAsync(
            $"/api/personnel/{id}",
            new { nom = "Abena Mvogo", prenom = "Jules", telephone = "699001122", email = "jules@exemple.cm", languesEnseignees = new[] { anglais }, dossier = Outils.Dossier() },
            HttpStatusCode.OK);
        Assert.Equal("Abena Mvogo", modifie.GetProperty("nom").GetString());

        JsonElement mute = await directeur.ModifierAsync(
            $"/api/personnel/{id}/poste",
            new { role = "Secretaire", siteId = bastos, languesEnseignees = Array.Empty<Guid>() },
            HttpStatusCode.OK);
        Assert.Equal(bastos, mute.Champ("siteId"));

        JsonElement listeBastos = await directeur.LireAsync($"/api/personnel/liste?siteId={bastos}&role=Secretaire");
        Assert.Equal(1, listeBastos.GetProperty("totalFiltre").GetInt32());

        await directeur.PosterAsync($"/api/personnel/{id}/desactivation", new { }, HttpStatusCode.OK);
        await directeur.PosterAsync($"/api/personnel/{id}/desactivation", new { }, HttpStatusCode.Conflict);
        JsonElement reactive = await directeur.PosterAsync($"/api/personnel/{id}/reactivation", new { }, HttpStatusCode.OK);
        Assert.True(reactive.GetProperty("actif").GetBoolean());

        string email = $"secretaire-personnel{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId = akwa }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");
        await secretaire.LireAsync($"/api/personnel/liste?siteId={akwa}", HttpStatusCode.Forbidden);
        await secretaire.LireAsync($"/api/personnel/{id}", HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task La_paie_et_la_piece_ne_sortent_que_dans_la_fiche_ouverte_par_le_directeur()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid akwa = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa paie {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid anglais = (await directeur.PosterAsync("/api/langues", new { nom = $"Anglais {n}", code = Outils.CodeLangue() }, HttpStatusCode.Created)).EnGuid();
        object Membre(object? dossier) => new
        {
            nom = "Abena", prenom = "Jules", telephone = "677123456", role = "Enseignant", siteId = akwa, languesEnseignees = new[] { anglais }, dossier,
        };

        // La pièce et le type de contrat sont obligatoires, et le message le dit.
        await directeur.PosterAsync("/api/personnel", Membre(null), HttpStatusCode.BadRequest);
        JsonElement refus = await directeur.PosterAsync(
            "/api/personnel", Membre(new { piece = new { type = "Cni", numero = "PIECE-SECRETE" } }), HttpStatusCode.BadRequest);
        Assert.Contains("contrat", refus.GetRawText());

        Guid id = (await directeur.PosterAsync(
            "/api/personnel",
            Membre(new
            {
                piece = new { type = "Cni", numero = "PIECE-SECRETE" },
                contrat = new { type = "Vacataire", debut = "2027-01-04" },
                etatCivil = new { ville = "Douala" },
                joursDisponibles = new[] { "Saturday", "Monday" },
                paie = new { mode = "Horaire", remuneration = 34567, numeroCnps = "CNPS-SECRET", mobileMoney = "677123456" },
                urgence = new { nom = "Paul Abena", lien = "Frère", telephone = "699001122" },
            }),
            HttpStatusCode.Created)).Champ("id");

        JsonElement dossier = (await directeur.LireAsync($"/api/personnel/{id}")).GetProperty("dossier");
        Assert.Equal(34567, dossier.GetProperty("paie").GetProperty("remuneration").GetInt32());
        Assert.Equal("Douala", dossier.GetProperty("etatCivil").GetProperty("ville").GetString());
        Assert.Equal(["Monday", "Saturday"], dossier.GetProperty("joursDisponibles").EnumerateArray().Select(j => j.GetString()));

        string email = $"secretaire-paie{n}@tests.cm";
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Secretaire2026!", role = "Secretaire", siteId = akwa }, HttpStatusCode.Created);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Secretaire2026!");
        await secretaire.LireAsync($"/api/personnel/{id}", HttpStatusCode.Forbidden);
        string[] ailleurs =
        [
            (await directeur.LireAsync($"/api/personnel/liste?siteId={akwa}")).GetRawText(),
            (await secretaire.LireAsync($"/api/langues/{anglais}/enseignants")).GetRawText(),
        ];
        Assert.All(ailleurs, reponse =>
        {
            Assert.Contains("Abena", reponse);
            Assert.DoesNotContain("SECRET", reponse);
            Assert.DoesNotContain("34567", reponse);
        });
    }
}
