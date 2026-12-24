using Shwo.Application.Plateforme;

namespace Shwo.Api.Common;

/// <summary>
/// Émet les factures d'abonnement et envoie les rappels d'échéance : au démarrage de l'API, puis toutes les six heures.
/// Sur l'hébergement gratuit, l'API s'endort sans visite et redémarre à la suivante. Une heure fixe serait donc souvent
/// manquée, alors qu'une vérification au réveil rattrape tout ce qui est en retard.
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

                // La facture d'abord : le rappel donne son numéro et son montant.
                int emises = await portee.ServiceProvider.GetRequiredService<EmettreFactures>().ExecuterAsync(stoppingToken);
                int prevenus = await portee.ServiceProvider.GetRequiredService<RappelerAbonnements>().ExecuterAsync(stoppingToken);
                if (emises + prevenus > 0)
                {
                    journal.LogInformation("Abonnements : {Emises} facture(s) émise(s), {Prevenus} centre(s) prévenu(s)", emises, prevenus);
                }
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // Une base injoignable ne doit pas arrêter l'API : on réessaie au passage suivant.
                journal.LogError(exception, "Les factures et les rappels d'abonnement n'ont pas pu être traités");
            }
        }
        while (await minuteur.WaitForNextTickAsync(stoppingToken));
    }
}
