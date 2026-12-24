using Shwo.Application.Plateforme;

namespace Shwo.Api.Common;

/// <summary>
/// Envoie les rappels de fin d'abonnement : au démarrage de l'API, puis toutes les six heures.
/// Sur l'hébergement gratuit, l'API s'endort sans visite et redémarre à la suivante. Une heure fixe serait donc souvent
/// manquée, alors qu'une vérification au réveil rattrape tout rappel en retard.
/// </summary>
internal sealed class VeilleAbonnements(IServiceScopeFactory portees, TimeProvider horloge, ILogger<VeilleAbonnements> journal)
    : BackgroundService
{
    private static readonly TimeSpan Intervalle = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer minuteur = new(Intervalle, horloge);
        do
        {
            try
            {
                await using AsyncServiceScope portee = portees.CreateAsyncScope();
                int prevenus = await portee.ServiceProvider.GetRequiredService<RappelerAbonnements>().ExecuterAsync(stoppingToken);
                if (prevenus > 0)
                {
                    journal.LogInformation("Rappel de fin d'abonnement envoyé à {Nombre} centre(s)", prevenus);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // Une base injoignable ne doit pas arrêter l'API : on réessaie au passage suivant.
                journal.LogError(exception, "Les rappels de fin d'abonnement n'ont pas pu être envoyés");
            }
        }
        while (await minuteur.WaitForNextTickAsync(stoppingToken));
    }
}
