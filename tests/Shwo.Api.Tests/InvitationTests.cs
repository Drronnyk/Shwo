using System.Net;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>
/// L'invitation de bout en bout : le directeur invite une secrétaire depuis sa fiche, elle ouvre le lien de l'e-mail,
/// choisit son mot de passe et se connecte.
/// </summary>
public sealed class InvitationTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private static string Jeton(string texte) => Uri.UnescapeDataString(texte.Split("jeton=")[1].Split('\n')[0].Trim());

    [Fact]
    public async Task La_secretaire_invitee_choisit_son_mot_de_passe_puis_se_connecte()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid akwa = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa invitation {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid id = (await directeur.PosterAsync(
            "/api/personnel",
            new { nom = "Ndongo", prenom = "Awa", telephone = "677123456", email = $"awa{n}@shwo.cm", role = "Secretaire", siteId = akwa, languesEnseignees = Array.Empty<Guid>(), dossier = Outils.Dossier() },
            HttpStatusCode.Created)).Champ("id");

        // L'onglet Compte propose l'adresse de la fiche.
        JsonElement avant = await directeur.LireAsync($"/api/personnel/{id}/compte");
        Assert.Equal("Aucun", avant.GetProperty("statut").GetString());
        Assert.Equal($"awa{n}@shwo.cm", avant.GetProperty("email").GetString());

        // Le directeur corrige l'adresse et envoie l'invitation.
        string email = $"awa.ndongo{n}@gmail.com";
        JsonElement invitation = await directeur.PosterAsync($"/api/personnel/{id}/invitation", new { email }, HttpStatusCode.OK);
        Assert.Equal("InvitationEnvoyee", invitation.GetProperty("statut").GetString());
        Assert.True(invitation.GetProperty("emailEnvoye").GetBoolean());
        Assert.Equal(email, (await directeur.LireAsync($"/api/personnel/{id}")).GetProperty("email").GetString());

        // Paramètres › Utilisateurs et accès : le compte porte le nom de la fiche, et attend l'acceptation.
        JsonElement utilisateur = (await directeur.LireAsync("/api/utilisateurs")).EnumerateArray()
            .Single(u => u.GetProperty("email").GetString() == email);
        Assert.Equal("InvitationEnvoyee", utilisateur.GetProperty("statut").GetString());
        Assert.Equal("Awa", utilisateur.GetProperty("prenom").GetString());
        Assert.Equal(id, utilisateur.Champ("membreId"));

        string jeton = Jeton(Assert.Single(api.BoiteDEnvoi.Pour(email)).Texte);
        HttpClient anonyme = api.CreateClient();

        // Avant de choisir son mot de passe, elle ne peut pas se connecter.
        await anonyme.PosterAsync("/api/auth/connexion", new { email, motDePasse = "" }, HttpStatusCode.Unauthorized);

        JsonElement page = await anonyme.PosterAsync("/api/auth/invitation/verification", new { jeton }, HttpStatusCode.OK);
        Assert.Equal(email, page.GetProperty("email").GetString());
        Assert.Equal("Awa", page.GetProperty("prenom").GetString());
        Assert.Equal("Ndongo", page.GetProperty("nom").GetString());

        // Un mot de passe sans caractère spécial est refusé, et le lien reste valable.
        JsonElement refus = await anonyme.PosterAsync(
            "/api/auth/invitation/acceptation",
            new { jeton, motDePasse = "Bienvenue2027", confirmation = "Bienvenue2027", prenom = "Awa Marie", nom = "Ndongo" },
            HttpStatusCode.BadRequest);
        Assert.Contains("caractère spécial", refus.GetProperty("detail").GetString());

        await anonyme.PosterAsync(
            "/api/auth/invitation/acceptation",
            new { jeton, motDePasse = "Bienvenue2027!", confirmation = "Bienvenue2027!", prenom = "Awa Marie", nom = "Ndongo" },
            HttpStatusCode.NoContent);

        // Le prénom saisi l'accueille, et corrige sa fiche.
        JsonElement moi = await (await api.ClientConnecteAsync(email, "Bienvenue2027!")).LireAsync("/api/auth/moi");
        Assert.Equal("Awa Marie", moi.GetProperty("prenom").GetString());
        Assert.Equal("Awa Marie Ndongo", moi.GetProperty("nom").GetString());
        Assert.Equal("Awa Marie", (await directeur.LireAsync($"/api/personnel/{id}")).GetProperty("prenom").GetString());
        Assert.Equal("Actif", (await directeur.LireAsync($"/api/personnel/{id}/compte")).GetProperty("statut").GetString());

        // Le lien ne sert qu'une fois, et un compte actif ne se réinvite pas.
        await anonyme.PosterAsync("/api/auth/invitation/verification", new { jeton }, HttpStatusCode.BadRequest);
        await directeur.PosterAsync($"/api/personnel/{id}/invitation", new { email }, HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Le_compte_suit_le_poste_puis_la_desactivation_de_la_fiche()
    {
        HttpClient directeur = await api.DirecteurAsync();
        int n = Outils.Unique();
        Guid akwa = (await directeur.PosterAsync("/api/sites", new { nom = $"Akwa poste {n}", ville = "Douala" }, HttpStatusCode.Created)).EnGuid();
        Guid anglais = (await directeur.PosterAsync("/api/langues", new { nom = $"Anglais {n}", code = Outils.CodeLangue() }, HttpStatusCode.Created)).EnGuid();
        string email = $"armand{n}@shwo.cm";
        Guid id = (await directeur.PosterAsync(
            "/api/personnel",
            new { nom = "Fotso", prenom = "Armand", telephone = "677123456", email, role = "Enseignant", siteId = akwa, languesEnseignees = new[] { anglais }, dossier = Outils.Dossier() },
            HttpStatusCode.Created)).Champ("id");

        await directeur.PosterAsync($"/api/personnel/{id}/invitation", new { email }, HttpStatusCode.OK);
        string jeton = Jeton(Assert.Single(api.BoiteDEnvoi.Pour(email)).Texte);
        await api.CreateClient().PosterAsync(
            "/api/auth/invitation/acceptation",
            new { jeton, motDePasse = "Bienvenue2027!", confirmation = "Bienvenue2027!", prenom = "Awa Marie", nom = "Ndongo" },
            HttpStatusCode.NoContent);
        HttpClient enseignant = await api.ClientConnecteAsync(email, "Bienvenue2027!");
        Assert.Equal("Enseignant", (await enseignant.LireAsync("/api/auth/moi")).GetProperty("role").GetString());

        // Le directeur le nomme secrétaire : sa session d'enseignant est coupée, il se reconnecte comme secrétaire.
        await directeur.ModifierAsync(
            $"/api/personnel/{id}/poste", new { role = "Secretaire", siteId = akwa, languesEnseignees = Array.Empty<Guid>() }, HttpStatusCode.OK);
        await enseignant.LireAsync("/api/auth/moi", HttpStatusCode.Unauthorized);
        HttpClient secretaire = await api.ClientConnecteAsync(email, "Bienvenue2027!");
        JsonElement moi = await secretaire.LireAsync("/api/auth/moi");
        Assert.Equal("Secretaire", moi.GetProperty("role").GetString());
        Assert.Equal(akwa, moi.GetProperty("siteId").GetGuid());

        // Il quitte le centre : sa session est coupée et il ne peut plus se connecter.
        await directeur.PosterAsync($"/api/personnel/{id}/desactivation", new { }, HttpStatusCode.OK);
        await secretaire.LireAsync("/api/auth/moi", HttpStatusCode.Unauthorized);
        await api.CreateClient().PosterAsync(
            "/api/auth/connexion", new { email, motDePasse = "Bienvenue2027!" }, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Seul_le_directeur_envoie_des_invitations()
    {
        HttpClient anonyme = api.CreateClient();

        await anonyme.PosterAsync($"/api/personnel/{Guid.NewGuid()}/invitation", new { email = "x@shwo.cm" }, HttpStatusCode.Unauthorized);
    }
}
