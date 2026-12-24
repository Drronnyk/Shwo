using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Shwo.Api.Common;

/// <summary>
/// Les limites de débit des appels ouverts à tous. Chaque demande de démo envoie un e-mail :
/// sans limite, un robot remplirait la boîte des administrateurs et viderait le quota d'envoi.
/// </summary>
public static class LimitesDebit
{
    public const string DemandesDemo = "demandes-demo";

    /// <summary>Largement plus que les vraies demandes, bien moins qu'un robot.</summary>
    public const int DemandesDemoParHeure = 20;

    /// <remarks>
    /// La limite compte toutes les demandes ensemble, pas celles de chaque adresse IP : derrière le relais de l'hébergeur,
    /// l'API ne voit pas toujours l'adresse du visiteur.
    /// </remarks>
    public static IServiceCollection AjouterLimitesDebit(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter(DemandesDemo, fenetre =>
            {
                fenetre.PermitLimit = DemandesDemoParHeure;
                fenetre.Window = TimeSpan.FromHours(1);
                fenetre.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                fenetre.QueueLimit = 0;
            });

            // Même forme d'erreur que le reste de l'API : le front affiche « detail ».
            options.OnRejected = async (contexte, _) =>
            {
                contexte.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await contexte.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new()
                {
                    HttpContext = contexte.HttpContext,
                    ProblemDetails = new ProblemDetails
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "trop-de-demandes",
                        Detail = "Trop de demandes ont été envoyées. Réessayez dans une heure.",
                    },
                });
            };
        });
}
