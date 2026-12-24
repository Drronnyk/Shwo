using System.Net;
using System.Text.Json;
using Shwo.Api.Common;
using Shwo.Application.Abstractions;

namespace Shwo.Api.Tests;

/// <summary>
/// Le formulaire « Demander une démo », ouvert à tous. Chaque test démarre sa propre API :
/// la limite de débit compte toutes les demandes ensemble, un test ne doit pas épuiser celle d'un autre.
/// </summary>
public sealed class DemandeDemoTests : IAsyncLifetime
{
    private readonly ApiShwo _api = new();

    public Task InitializeAsync() => _api.InitializeAsync();

    public Task DisposeAsync() => ((IAsyncLifetime)_api).DisposeAsync();

    [Fact]
    public async Task Un_visiteur_sans_compte_demande_une_demo_et_l_administrateur_recoit_un_e_mail()
    {
        HttpClient visiteur = _api.CreateClient();

        await visiteur.PosterAsync("/api/demandes-demo", new { email = "centre@exemple.cm" }, HttpStatusCode.Accepted);

        MessageEmail message = Assert.Single(_api.BoiteDEnvoi.Pour(ApiShwo.EmailDirecteur));
        Assert.Equal("centre@exemple.cm", message.ReponseA);
    }

    [Fact]
    public async Task Une_adresse_invalide_est_refusee_avec_une_explication()
    {
        JsonElement refus = await _api.CreateClient().PosterAsync(
            "/api/demandes-demo", new { email = "centre" }, HttpStatusCode.BadRequest);

        Assert.Contains("n'est pas valide", refus.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Au_dela_de_la_limite_les_demandes_sont_refusees_mais_le_reste_de_l_api_repond()
    {
        HttpClient visiteur = _api.CreateClient();
        for (int i = 0; i < LimitesDebit.DemandesDemoParHeure; i++)
        {
            await visiteur.PosterAsync("/api/demandes-demo", new { email = "centre@exemple.cm" }, HttpStatusCode.Accepted);
        }

        JsonElement refus = await visiteur.PosterAsync(
            "/api/demandes-demo", new { email = "centre@exemple.cm" }, HttpStatusCode.TooManyRequests);

        Assert.Contains("Réessayez dans une heure", refus.GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.OK, (await visiteur.GetAsync("/api/sante")).StatusCode);
    }
}
