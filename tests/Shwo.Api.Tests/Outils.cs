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

    public static Guid EnGuid(this JsonElement element) => element.GetGuid();

    public static Guid Champ(this JsonElement element, string nom) => element.GetProperty(nom).GetGuid();
}
