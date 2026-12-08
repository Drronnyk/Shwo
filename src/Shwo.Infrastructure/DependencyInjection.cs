using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shwo.Application.Abstractions;
using Shwo.Infrastructure.Persistance;
using Shwo.Infrastructure.Persistance.Depots;

namespace Shwo.Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Branche PostgreSQL et les dépôts. Appelée une seule fois, dans Program.cs (la composition root).
    /// </summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connexionPostgres)
    {
        if (string.IsNullOrWhiteSpace(connexionPostgres))
        {
            throw new InvalidOperationException(
                "La chaîne de connexion « ConnectionStrings:Shwo » est absente de la configuration.");
        }

        services.AddDbContext<ShwoDbContext>(options => options.UseNpgsql(connexionPostgres));

        // Un seul DbContext par requête HTTP : l'unité de travail et les dépôts partagent la même instance.
        services.AddScoped<IUniteDeTravail>(sp => sp.GetRequiredService<ShwoDbContext>());
        services.AddScoped<ISiteDepot, SiteDepot>();
        services.AddScoped<ILangueDepot, LangueDepot>();
        services.AddScoped<ITarifDepot, TarifDepot>();
        services.AddScoped<IApprenantDepot, ApprenantDepot>();
        services.AddScoped<IInscriptionDepot, InscriptionDepot>();

        return services;
    }
}
