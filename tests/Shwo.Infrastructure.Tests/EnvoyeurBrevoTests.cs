using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shwo.Application.Abstractions;
using Shwo.Infrastructure.Emails;

namespace Shwo.Infrastructure.Tests;

/// <summary>
/// L'envoi par l'API de Brevo, sans réseau : un faux serveur HTTP enregistre la requête et répond ce qu'on lui dit.
/// </summary>
public sealed class EnvoyeurBrevoTests
{
    private static readonly MessageEmail Message = new(
        "awa@gmail.com", "Bienvenue sur Shwo", "<p>Bonjour Awa</p>", "Bonjour Awa");

    private static (EnvoyeurBrevo Envoyeur, FauxServeur Serveur) Creer(HttpStatusCode reponse = HttpStatusCode.Created)
    {
        FauxServeur serveur = new(reponse);
        HttpClient client = new(serveur) { BaseAddress = new Uri(EnvoyeurBrevo.AdresseApi) };
        OptionsEmail options = new()
        {
            CleApiBrevo = "xkeysib-test",
            ExpediteurEmail = "noreply@shwo.test",
            ExpediteurNom = "Shwo",
        };
        return (new EnvoyeurBrevo(client, Options.Create(options), NullLogger<EnvoyeurBrevo>.Instance), serveur);
    }

    [Fact]
    public async Task Le_message_part_vers_l_api_transactionnelle_avec_la_cle_dans_l_en_tete()
    {
        (EnvoyeurBrevo envoyeur, FauxServeur serveur) = Creer();

        await envoyeur.EnvoyerAsync(Message, CancellationToken.None);

        HttpRequestMessage requete = Assert.Single(serveur.Requetes).Requete;
        Assert.Equal(HttpMethod.Post, requete.Method);
        Assert.Equal("https://api.brevo.com/v3/smtp/email", requete.RequestUri!.ToString());
        Assert.Equal("xkeysib-test", Assert.Single(requete.Headers.GetValues("api-key")));
    }

    [Fact]
    public async Task Un_message_d_un_centre_porte_son_nom_et_recoit_les_reponses_a_son_adresse()
    {
        (EnvoyeurBrevo envoyeur, FauxServeur serveur) = Creer();

        await envoyeur.EnvoyerAsync(
            Message with { ReponseA = "contact@bingdeutsch.cm", NomExpediteur = "BingDeutsch" }, CancellationToken.None);
        await envoyeur.EnvoyerAsync(Message, CancellationToken.None);

        JsonElement duCentre = JsonDocument.Parse(serveur.Requetes[0].Corps).RootElement;
        Assert.Equal("noreply@shwo.test", duCentre.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("BingDeutsch", duCentre.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal("contact@bingdeutsch.cm", duCentre.GetProperty("replyTo").GetProperty("email").GetString());
        Assert.False(JsonDocument.Parse(serveur.Requetes[1].Corps).RootElement.TryGetProperty("replyTo", out _));
    }

    [Fact]
    public async Task Le_corps_porte_l_expediteur_le_destinataire_l_objet_et_les_deux_versions_du_texte()
    {
        (EnvoyeurBrevo envoyeur, FauxServeur serveur) = Creer();

        await envoyeur.EnvoyerAsync(Message, CancellationToken.None);

        JsonElement corps = JsonDocument.Parse(Assert.Single(serveur.Requetes).Corps).RootElement;
        Assert.Equal("noreply@shwo.test", corps.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("Shwo", corps.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal("awa@gmail.com", corps.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Equal("Bienvenue sur Shwo", corps.GetProperty("subject").GetString());
        Assert.Equal("<p>Bonjour Awa</p>", corps.GetProperty("htmlContent").GetString());
        Assert.Equal("Bonjour Awa", corps.GetProperty("textContent").GetString());
    }

    [Fact]
    public async Task Une_reponse_201_de_brevo_est_un_envoi_reussi()
    {
        (EnvoyeurBrevo envoyeur, _) = Creer(HttpStatusCode.Created);

        Assert.True(await envoyeur.EnvoyerAsync(Message, CancellationToken.None));
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Un_refus_de_brevo_est_un_echec_sans_exception(HttpStatusCode reponse)
    {
        (EnvoyeurBrevo envoyeur, _) = Creer(reponse);

        Assert.False(await envoyeur.EnvoyerAsync(Message, CancellationToken.None));
    }

    [Fact]
    public async Task Brevo_injoignable_est_un_echec_sans_exception()
    {
        HttpClient client = new(new ServeurInjoignable()) { BaseAddress = new Uri(EnvoyeurBrevo.AdresseApi) };
        EnvoyeurBrevo envoyeur = new(
            client,
            Options.Create(new OptionsEmail { CleApiBrevo = "xkeysib-test", ExpediteurEmail = "noreply@shwo.test" }),
            NullLogger<EnvoyeurBrevo>.Instance);

        Assert.False(await envoyeur.EnvoyerAsync(Message, CancellationToken.None));
    }

    private sealed class FauxServeur(HttpStatusCode reponse) : HttpMessageHandler
    {
        public List<(HttpRequestMessage Requete, string Corps)> Requetes { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string corps = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requetes.Add((request, corps));
            return new HttpResponseMessage(reponse) { Content = new StringContent("{}") };
        }
    }

    private sealed class ServeurInjoignable : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("Connexion refusée");
    }
}
