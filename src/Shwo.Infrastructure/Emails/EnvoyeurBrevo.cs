using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Shwo.Application.Abstractions;

namespace Shwo.Infrastructure.Emails;

/// <summary>
/// Envoie par l'API transactionnelle de Brevo (POST /v3/smtp/email). Plutôt que le SMTP : un seul appel HTTPS,
/// une erreur lisible en JSON, et pas de port 587 à ouvrir chez l'hébergeur.
/// </summary>
internal sealed class EnvoyeurBrevo(HttpClient client, IOptions<OptionsEmail> options, ILogger<EnvoyeurBrevo> journal)
    : IEnvoyeurEmail
{
    public const string AdresseApi = "https://api.brevo.com/v3/";

    public async Task<bool> EnvoyerAsync(MessageEmail message, CancellationToken ct)
    {
        OptionsEmail reglages = options.Value;
        CorpsBrevo corps = new(
            new AdresseBrevo(reglages.ExpediteurEmail, message.NomExpediteur ?? reglages.ExpediteurNom),
            [new AdresseBrevo(message.Destinataire, null)],
            message.Objet,
            message.Html,
            message.Texte,
            message.ReponseA is null ? null : new AdresseBrevo(message.ReponseA, message.NomExpediteur));

        using HttpRequestMessage requete = new(HttpMethod.Post, "smtp/email") { Content = JsonContent.Create(corps) };
        requete.Headers.Add("api-key", reglages.CleApiBrevo);

        try
        {
            using HttpResponseMessage reponse = await client.SendAsync(requete, ct);
            if (reponse.IsSuccessStatusCode)
            {
                journal.LogInformation("E-mail « {Objet} » confié à Brevo pour {Destinataire}", message.Objet, message.Destinataire);
                return true;
            }

            // Le corps de l'erreur dit pourquoi (expéditeur non vérifié, clé invalide, quota atteint…) : on le garde.
            string detail = await reponse.Content.ReadAsStringAsync(ct);
            journal.LogError(
                "Brevo a refusé l'e-mail « {Objet} » pour {Destinataire} : {Statut} {Detail}",
                message.Objet, message.Destinataire, (int)reponse.StatusCode, detail);
            return false;
        }
        catch (HttpRequestException erreur)
        {
            journal.LogError(erreur, "Brevo injoignable pour l'e-mail « {Objet} » à {Destinataire}", message.Objet, message.Destinataire);
            return false;
        }
    }

    private sealed record AdresseBrevo(
        [property: JsonPropertyName("email")] string Email,
        [property: JsonPropertyName("name"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Nom);

    private sealed record CorpsBrevo(
        [property: JsonPropertyName("sender")] AdresseBrevo Expediteur,
        [property: JsonPropertyName("to")] AdresseBrevo[] Destinataires,
        [property: JsonPropertyName("subject")] string Objet,
        [property: JsonPropertyName("htmlContent")] string Html,
        [property: JsonPropertyName("textContent")] string Texte,
        [property: JsonPropertyName("replyTo"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AdresseBrevo? ReponseA);
}
