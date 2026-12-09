using Shwo.Application.Inscriptions;

namespace Shwo.Api.Taches;

/// <summary>
/// Lance <see cref="GenererMensualites"/> au démarrage de l'API, puis chaque nuit à 1 h (heure de Douala).
/// </summary>
/// <remarks>
/// Le passage au démarrage rattrape une nuit manquée (serveur arrêté, redémarrage) : sans risque,
/// car la génération ne crée jamais deux fois le même mois.
/// Un BackgroundService vit aussi longtemps que l'application : il crée une portée (scope) à chaque passage
/// pour obtenir un DbContext neuf, comme le ferait une requête HTTP.
/// Désactivable avec « TacheMensualites:Active = false » (les tests d'intégration le font).
/// </remarks>
public sealed class TacheMensualites(
    IServiceScopeFactory portees,
    TimeProvider horloge,
    ILogger<TacheMensualites> journal) : BackgroundService
{
    public const string SectionConfiguration = "TacheMensualites";

    /// <summary>Heure locale du passage quotidien. 1 h : après minuit, quand le guichet est fermé.</summary>
    public static readonly TimeOnly HeureDePassage = new(1, 0);

    private static readonly TimeSpan DecalageCameroun = TimeSpan.FromHours(1);

    /// <summary>Le temps à attendre jusqu'au prochain 1 h du matin à Douala (jamais zéro).</summary>
    public static TimeSpan DelaiAvantProchainPassage(DateTimeOffset maintenant)
    {
        DateTimeOffset local = maintenant.ToOffset(DecalageCameroun);
        DateTimeOffset passage = new(DateOnly.FromDateTime(local.DateTime), HeureDePassage, DecalageCameroun);

        if (passage <= local)
        {
            passage = passage.AddDays(1);
        }

        return passage - local;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await PasserAsync(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            TimeSpan delai = DelaiAvantProchainPassage(horloge.GetUtcNow());
            try
            {
                await Task.Delay(delai, horloge, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return; // Arrêt de l'application.
            }

            await PasserAsync(stoppingToken);
        }
    }

    private async Task PasserAsync(CancellationToken ct)
    {
        try
        {
            await using AsyncServiceScope portee = portees.CreateAsyncScope();
            GenererMensualites generer = portee.ServiceProvider.GetRequiredService<GenererMensualites>();
            await generer.ExecuterAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Arrêt pendant le passage : rien à signaler, le prochain démarrage rattrapera.
        }
        catch (Exception erreur)
        {
            // Une erreur (base injoignable…) ne doit pas arrêter l'API : on réessaiera au prochain passage.
            journal.LogError(erreur, "La génération quotidienne des mensualités a échoué");
        }
    }
}
