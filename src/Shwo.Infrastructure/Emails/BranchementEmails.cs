using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shwo.Application.Abstractions;

namespace Shwo.Infrastructure.Emails;

public static class BranchementEmails
{
    /// <summary>
    /// Branche l'envoi des e-mails : Brevo si « Email:CleApiBrevo » est renseignée, le journal sinon.
    /// Refuse de démarrer avec une clé mais sans expéditeur : Brevo refuserait chaque message.
    /// </summary>
    public static IServiceCollection AddEmails(this IServiceCollection services, IConfiguration configuration)
    {
        OptionsEmail reglages = configuration.GetSection(OptionsEmail.Section).Get<OptionsEmail>() ?? new OptionsEmail();
        services.Configure<OptionsEmail>(configuration.GetSection(OptionsEmail.Section));

        if (string.IsNullOrWhiteSpace(reglages.CleApiBrevo))
        {
            services.AddSingleton<IEnvoyeurEmail, EnvoyeurJournal>();
            return services;
        }

        if (string.IsNullOrWhiteSpace(reglages.ExpediteurEmail))
        {
            throw new InvalidOperationException(
                "« Email:CleApiBrevo » est renseignée mais pas « Email:ExpediteurEmail » : "
                + "indiquez l'adresse d'expédition vérifiée dans Brevo.");
        }

        services.AddHttpClient<IEnvoyeurEmail, EnvoyeurBrevo>(client =>
        {
            client.BaseAddress = new Uri(EnvoyeurBrevo.AdresseApi);
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        return services;
    }
}
