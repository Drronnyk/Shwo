using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Shwo.Api.Tests;

/// <summary>Petits raccourcis pour écrire les scénarios lisiblement.</summary>
internal static class Outils
{
    private static int _compteur;

    /// <summary>Un suffixe unique : les tests d'une classe partagent la même base.</summary>
    public static int Unique() => Interlocked.Increment(ref _compteur);

    /// <summary>Un code de langue de 2 lettres jamais utilisé (« ba », « bb »…).</summary>
    public static string CodeLangue()
    {
        int n = Unique();
        return new([(char)('b' + (n / 26 % 24)), (char)('a' + (n % 26))]);
    }

    public static async Task<JsonElement> PosterAsync(this HttpClient client, string url, object corps, HttpStatusCode attendu)
    {
        HttpResponseMessage reponse = await client.PostAsJsonAsync(url, corps);
        return await VerifierAsync(reponse, attendu);
    }

    public static async Task<JsonElement> ModifierAsync(this HttpClient client, string url, object corps, HttpStatusCode attendu)
    {
        HttpResponseMessage reponse = await client.PutAsJsonAsync(url, corps);
        return await VerifierAsync(reponse, attendu);
    }

    public static async Task<JsonElement> LireAsync(this HttpClient client, string url, HttpStatusCode attendu = HttpStatusCode.OK)
    {
        HttpResponseMessage reponse = await client.GetAsync(url);
        return await VerifierAsync(reponse, attendu);
    }

    private static async Task<JsonElement> VerifierAsync(HttpResponseMessage reponse, HttpStatusCode attendu)
    {
        string contenu = await reponse.Content.ReadAsStringAsync();

        // En cas d'échec, le message montre le corps de la réponse : on comprend tout de suite pourquoi.
        Assert.True(reponse.StatusCode == attendu, $"Attendu {(int)attendu}, reçu {(int)reponse.StatusCode} : {contenu}");

        return string.IsNullOrEmpty(contenu) ? default : JsonDocument.Parse(contenu).RootElement.Clone();
    }

    /// <summary>Le profil d'un apprenant majeur : le strict nécessaire pour l'enregistrer.</summary>
    public static object Profil() => new
    {
        piece = new { type = "Cni", numero = "123456789" },
        etatCivil = new { dateNaissance = "1998-04-12" },
    };

    /// <summary>Le dossier d'un membre du personnel : le strict nécessaire pour l'enregistrer.</summary>
    public static object Dossier() => new
    {
        piece = new { type = "Cni", numero = "123456789" },
        contrat = new { type = "Cdi" },
    };

    /// <summary>Aujourd'hui à Douala, comme l'API le calcule.</summary>
    public static DateOnly AujourdHui => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(1));

    /// <summary>Ouvre une session de cours, à partir d'aujourd'hui par défaut, et renvoie son identifiant.</summary>
    public static async Task<Guid> OuvrirSessionAsync(this HttpClient client, Guid siteId, Guid langueId, string niveau, DateOnly? debut = null) =>
        (await client.PosterAsync(
            "/api/sessions",
            new { siteId, langueId, niveau, reglages = new { dateDebut = debut ?? AujourdHui } },
            HttpStatusCode.Created)).Champ("id");

    /// <summary>Ouvre une session de cours pour l'apprenant et l'y inscrit.</summary>
    public static async Task<JsonElement> InscrireAsync(
        this HttpClient client, Guid apprenantId, Guid siteId, Guid langueId, string niveau, HttpStatusCode attendu = HttpStatusCode.Created) =>
        await client.PosterAsync(
            "/api/inscriptions", new { apprenantId, sessionId = await client.OuvrirSessionAsync(siteId, langueId, niveau) }, attendu);

    public static Guid EnGuid(this JsonElement element) => element.GetGuid();

    public static Guid Champ(this JsonElement element, string nom) => element.GetProperty(nom).GetGuid();
}
