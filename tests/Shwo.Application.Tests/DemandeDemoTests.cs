using Microsoft.Extensions.Logging.Abstractions;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Application.Tests.Fakes;

namespace Shwo.Application.Tests;

/// <summary>« Demander une démo », depuis la page d'accueil publique.</summary>
public class DemandeDemoTests
{
    private readonly FauxPlateformeDepot _plateforme = new() { EmailsAdministrateurs = { "admin@shwo.cm" } };
    private readonly FauxEnvoyeurEmail _envoyeur = new();

    private Task<Resultat<bool>> DemanderAsync(string? email) =>
        new DemanderDemo(_plateforme, _envoyeur, NullLogger<DemanderDemo>.Instance).ExecuterAsync(new(email));

    [Fact]
    public async Task La_demande_part_aux_administrateurs_et_leur_reponse_au_visiteur()
    {
        _plateforme.EmailsAdministrateurs.Add("associe@shwo.cm");

        Resultat<bool> resultat = await DemanderAsync("  Centre@Exemple.cm ");

        Assert.True(resultat.EstSucces);
        Assert.Equal(["admin@shwo.cm", "associe@shwo.cm"], _envoyeur.Envoyes.Select(m => m.Destinataire));
        Assert.All(_envoyeur.Envoyes, m =>
        {
            Assert.Equal("centre@exemple.cm", m.ReponseA);
            Assert.Contains("centre@exemple.cm", m.Texte);
            Assert.Contains("centre@exemple.cm", m.Html);
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("centre")]
    [InlineData("centre@exemple")]
    [InlineData("Un nom <centre@exemple.cm>")]
    public async Task Une_adresse_invalide_est_refusee_et_rien_ne_part(string? email)
    {
        Resultat<bool> resultat = await DemanderAsync(email);

        Assert.False(resultat.EstSucces);
        Assert.Empty(_envoyeur.Envoyes);
    }

    [Fact]
    public async Task Une_adresse_trop_longue_est_refusee() =>
        Assert.False((await DemanderAsync($"{new string('a', 250)}@exemple.cm")).EstSucces);

    [Fact]
    public async Task Si_aucun_e_mail_ne_part_le_visiteur_le_sait()
    {
        _envoyeur.EnPanne = true;

        Resultat<bool> resultat = await DemanderAsync("centre@exemple.cm");

        Assert.Contains("n'a pas pu être envoyée", resultat.Erreur!.Message);
    }

    [Fact]
    public async Task Sans_administrateur_la_demande_n_est_pas_perdue_en_silence()
    {
        _plateforme.EmailsAdministrateurs.Clear();

        Assert.False((await DemanderAsync("centre@exemple.cm")).EstSucces);
    }
}
