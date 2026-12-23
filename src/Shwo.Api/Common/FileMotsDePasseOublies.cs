using System.Threading.Channels;
using Shwo.Application.Securite;

namespace Shwo.Api.Common;

/// <summary>
/// Les demandes « mot de passe oublié » en attente. L'API répond avant de chercher le compte : sinon, une réponse plus
/// lente (le temps d'envoyer l'e-mail) trahirait les adresses qui ont un compte.
/// La file est en mémoire : une demande perdue à l'arrêt de l'API se refait d'un clic.
/// </summary>
public sealed class FileMotsDePasseOublies
{
    // Bornée : un afflux de demandes ne peut pas remplir la mémoire. Pleine, elle ignore les nouvelles.
    private readonly Channel<string> _demandes = Channel.CreateBounded<string>(
        new BoundedChannelOptions(200) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });

    public void Ajouter(string email) => _demandes.Writer.TryWrite(email);

    public IAsyncEnumerable<string> LireAsync(CancellationToken ct) => _demandes.Reader.ReadAllAsync(ct);
}

/// <summary>Traite les demandes une par une, en arrière-plan, chacune avec son propre DbContext.</summary>
internal sealed class TraitementMotsDePasseOublies(
    FileMotsDePasseOublies file, IServiceScopeFactory portees, ILogger<TraitementMotsDePasseOublies> journal) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (string email in file.LireAsync(stoppingToken))
        {
            try
            {
                await using AsyncServiceScope portee = portees.CreateAsyncScope();
                await portee.ServiceProvider.GetRequiredService<DemanderReinitialisation>().ExecuterAsync(email, stoppingToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
            {
                // Une demande en échec (base injoignable…) ne doit pas arrêter les suivantes, ni l'API.
                journal.LogError(exception, "Une demande « mot de passe oublié » a échoué");
            }
        }
    }
}
