using System.Net;
using System.Text.Json;
using Shwo.Application.Abstractions;

namespace Shwo.Api.Tests;

/// <summary>« Mot de passe oublié » de bout en bout : demande, e-mail, nouveau mot de passe, connexion.</summary>
public sealed class MotDePasseOublieTests(ApiShwo api) : IClassFixture<ApiShwo>
{
    private const string Nouveau = "Nouveau2027!";

    private async Task<string> CreerDirecteurAsync()
    {
        string email = $"oubli{Outils.Unique()}@shwo.cm";
        HttpClient directeur = await api.DirecteurAsync();
        await directeur.PosterAsync(
            "/api/utilisateurs", new { email, motDePasse = "Ancien2026!!", role = "Directeur", siteId = (Guid?)null }, HttpStatusCode.Created);
        return email;
    }

    /// <summary>L'envoi se fait après la réponse : on attend l'e-mail, dix secondes au plus.</summary>
    private async Task<MessageEmail> AttendreEmailAsync(string email)
    {
        for (int i = 0; i < 200; i++)
        {
            if (api.BoiteDEnvoi.Pour(email) is [MessageEmail message, ..])
            {
                return message;
            }

            await Task.Delay(50);
        }

        throw new TimeoutException($"Aucun e-mail pour {email}.");
    }

    [Fact]
    public async Task La_personne_choisit_un_nouveau_mot_de_passe_depuis_le_lien_puis_se_connecte()
    {
        string email = await CreerDirecteurAsync();
        HttpClient dejaConnecte = await api.ClientConnecteAsync(email, "Ancien2026!!");
        HttpClient anonyme = api.CreateClient();

        await anonyme.PosterAsync("/api/auth/mot-de-passe-oublie", new { email }, HttpStatusCode.Accepted);

        string texte = (await AttendreEmailAsync(email)).Texte;
        Assert.Contains("/reinitialiser-mot-de-passe?jeton=", texte);
        string jeton = Uri.UnescapeDataString(texte.Split("jeton=")[1].Split('\n')[0].Trim());

        JsonElement lien = await anonyme.PosterAsync("/api/auth/mot-de-passe-oublie/verification", new { jeton }, HttpStatusCode.OK);
        Assert.Equal(email, lien.GetProperty("email").GetString());

        JsonElement refus = await anonyme.PosterAsync(
            "/api/auth/mot-de-passe-oublie/reinitialisation",
            new { jeton, motDePasse = "SansSpecial2027", confirmation = "SansSpecial2027" },
            HttpStatusCode.BadRequest);
        Assert.Contains("caractère spécial", refus.GetProperty("detail").GetString());

        await anonyme.PosterAsync(
            "/api/auth/mot-de-passe-oublie/reinitialisation",
            new { jeton, motDePasse = Nouveau, confirmation = Nouveau },
            HttpStatusCode.NoContent);

        // Les sessions ouvertes sont coupées, l'ancien mot de passe ne marche plus, le lien non plus.
        await dejaConnecte.LireAsync("/api/auth/moi", HttpStatusCode.Unauthorized);
        await anonyme.PosterAsync("/api/auth/connexion", new { email, motDePasse = "Ancien2026!!" }, HttpStatusCode.Unauthorized);
        await api.ClientConnecteAsync(email, Nouveau);
        await anonyme.PosterAsync("/api/auth/mot-de-passe-oublie/verification", new { jeton }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Une_adresse_inconnue_recoit_la_meme_reponse_et_aucun_e_mail()
    {
        string inconnue = $"inconnu{Outils.Unique()}@shwo.cm";
        string connue = await CreerDirecteurAsync();
        HttpClient anonyme = api.CreateClient();

        await anonyme.PosterAsync("/api/auth/mot-de-passe-oublie", new { email = inconnue }, HttpStatusCode.Accepted);

        // Les demandes sont traitées dans l'ordre : quand la seconde est partie, la première a été traitée.
        await anonyme.PosterAsync("/api/auth/mot-de-passe-oublie", new { email = connue }, HttpStatusCode.Accepted);
        await AttendreEmailAsync(connue);
        Assert.Empty(api.BoiteDEnvoi.Pour(inconnue));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Une_demande_sans_adresse_est_refusee(string? email) =>
        await api.CreateClient().PosterAsync("/api/auth/mot-de-passe-oublie", new { email }, HttpStatusCode.BadRequest);
}
