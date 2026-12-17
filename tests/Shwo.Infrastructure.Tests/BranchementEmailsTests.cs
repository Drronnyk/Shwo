using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shwo.Application.Abstractions;
using Shwo.Infrastructure.Emails;

namespace Shwo.Infrastructure.Tests;

/// <summary>Le choix de l'envoyeur selon la configuration : Brevo si la clé est là, le journal sinon.</summary>
public sealed class BranchementEmailsTests
{
    private static IEnvoyeurEmail Envoyeur(Dictionary<string, string?> valeurs)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(valeurs).Build();
        ServiceCollection services = new();
        services.AddLogging();
        services.AddEmails(configuration);
        return services.BuildServiceProvider().GetRequiredService<IEnvoyeurEmail>();
    }

    [Fact]
    public void Sans_cle_brevo_les_emails_sont_ecrits_dans_le_journal()
    {
        Assert.IsType<EnvoyeurJournal>(Envoyeur([]));
    }

    [Fact]
    public void Avec_une_cle_brevo_et_un_expediteur_les_emails_partent_par_brevo()
    {
        IEnvoyeurEmail envoyeur = Envoyeur(new()
        {
            ["Email:CleApiBrevo"] = "xkeysib-test",
            ["Email:ExpediteurEmail"] = "noreply@shwo.test",
        });

        Assert.IsType<EnvoyeurBrevo>(envoyeur);
    }

    [Fact]
    public void Une_cle_brevo_sans_expediteur_empeche_de_demarrer()
    {
        InvalidOperationException erreur = Assert.Throws<InvalidOperationException>(
            () => Envoyeur(new() { ["Email:CleApiBrevo"] = "xkeysib-test" }));

        Assert.Contains("Email:ExpediteurEmail", erreur.Message);
    }
}
