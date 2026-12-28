using Shwo.Application.Common;

namespace Shwo.Application.Plateforme;

/// <summary>
/// Prévient les écrans ouverts d'un centre que son accès a pu changer (blocage, déblocage, nouvel abonnement), pour
/// qu'ils n'attendent pas le prochain clic. Ce n'est qu'une sonnette : elle ne dit pas ce qui a changé, l'écran le
/// demande ensuite à l'API. Le vrai refus, lui, se fait à chaque requête (<see cref="VerifierAbonnement"/>).
/// </summary>
/// <remarks>
/// Tout est en mémoire : un écran qui attend n'interroge pas la base, qui peut donc se mettre en veille. Si l'API
/// redémarre, la version change et les écrans vérifient d'eux-mêmes. Prévu pour une seule instance de l'API.
/// </remarks>
public sealed class SignalAcces(TimeProvider horloge)
{
    private readonly string _demarrage = Guid.NewGuid().ToString("N")[..8];
    private readonly Dictionary<Guid, int> _changements = [];
    private readonly Dictionary<Guid, TaskCompletionSource> _attentes = [];
    private readonly Lock _verrou = new();

    /// <summary>À appeler une fois le changement enregistré : l'écran prévenu relit aussitôt la base.</summary>
    public void Signaler(Guid centreId)
    {
        lock (_verrou)
        {
            _changements[centreId] = _changements.GetValueOrDefault(centreId) + 1;
            if (_attentes.Remove(centreId, out TaskCompletionSource? attente))
            {
                attente.SetResult();
            }
        }
    }

    /// <summary>Attend que la version diffère de celle que l'écran connaît, au plus <paramref name="delai"/>.</summary>
    /// <returns>La version actuelle.</returns>
    public async Task<string> AttendreAsync(Guid centreId, string? connue, TimeSpan delai, CancellationToken ct)
    {
        Task changement;
        lock (_verrou)
        {
            if (Version(centreId) != connue)
            {
                return Version(centreId);
            }

            if (!_attentes.TryGetValue(centreId, out TaskCompletionSource? attente))
            {
                _attentes[centreId] = attente = new(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            changement = attente.Task;
        }

        try
        {
            await changement.WaitAsync(delai, horloge, ct);
        }
        catch (TimeoutException)
        {
            // Rien n'a changé : l'écran redemandera.
        }

        lock (_verrou)
        {
            return Version(centreId);
        }
    }

    /// <summary>La date en fait partie : à minuit, un abonnement peut prendre fin sans que personne n'agisse.</summary>
    private string Version(Guid centreId) =>
        $"{_demarrage}-{_changements.GetValueOrDefault(centreId)}-{horloge.AujourdHui():yyyyMMdd}";
}
