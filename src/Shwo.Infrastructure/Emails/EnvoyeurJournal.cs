using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;

namespace Shwo.Infrastructure.Emails;

/// <summary>
/// L'envoyeur quand Brevo n'est pas configuré (en local, dans les tests) : l'e-mail est écrit dans le journal
/// de l'API au lieu de partir. On peut ainsi suivre un lien de bienvenue sans boîte mail ni clé API.
/// </summary>
internal sealed class EnvoyeurJournal(ILogger<EnvoyeurJournal> journal) : IEnvoyeurEmail
{
    public Task<bool> EnvoyerAsync(MessageEmail message, CancellationToken ct)
    {
        journal.LogWarning(
            "E-mail non envoyé (Brevo n'est pas configuré) pour {Destinataire} — « {Objet} » :\n{Texte}",
            message.Destinataire, message.Objet, message.Texte);
        return Task.FromResult(true);
    }
}
