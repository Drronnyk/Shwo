using Microsoft.Extensions.Logging;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Inscriptions;

/// <summary>Ce qu'a fait un passage de la tâche quotidienne, pour le journal.</summary>
public sealed record GenerationMensualites(DateOnly Date, int InscriptionsConcernees, int MensualitesCreees);

/// <summary>
/// La tâche quotidienne : ajoute en base les mensualités arrivées à leur jour anniversaire,
/// sur toutes les inscriptions actives de tous les sites.
/// </summary>
/// <remarks>
/// Sans elle, une mensualité n'existait en base qu'au prochain paiement ou changement de statut :
/// la fiche l'affichait (calcul à la volée) mais une liste faite en base ne la voyait pas.
/// Rejouer la tâche ne crée jamais de doublon : le domaine ne génère que les mois pas encore facturés,
/// et rattrape tous ceux manqués si le serveur était arrêté.
/// Pas de périmètre de site : c'est le serveur qui l'exécute, pas une personne connectée.
/// </remarks>
public sealed class GenererMensualites(
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    ILogger<GenererMensualites> journal)
{
    public async Task<GenerationMensualites> ExecuterAsync(CancellationToken ct = default)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        IReadOnlyList<Inscription> actives = await inscriptions.ListerActivesAsync(ct);

        int concernees = 0;
        int creees = 0;
        foreach (Inscription inscription in actives)
        {
            int avant = inscription.Echeances.Count;
            inscription.GenererEcheancesJusquAu(aujourdHui);
            int ajoutees = inscription.Echeances.Count - avant;

            if (ajoutees > 0)
            {
                concernees++;
                creees += ajoutees;
            }
        }

        // Rien de nouveau : inutile d'ouvrir une transaction.
        if (creees > 0)
        {
            await uniteDeTravail.SauvegarderAsync(ct);
        }

        journal.LogInformation(
            "Mensualités du {Date:dd/MM/yyyy} : {Creees} créée(s) sur {Concernees} inscription(s), {Actives} inscription(s) active(s) parcourue(s)",
            aujourdHui, creees, concernees, actives.Count);

        return new GenerationMensualites(aujourdHui, concernees, creees);
    }
}
