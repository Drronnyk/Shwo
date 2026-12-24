using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Sessions;

namespace Shwo.Application.Inscriptions;

/// <summary>
/// Un inscrit passe du matin au soir : une autre session du même cours, dans le même site et aux mêmes dates,
/// s'il y reste une place. Ses paiements et ce qu'il doit ne bougent pas.
/// </summary>
public sealed class ChangerDeCreneau(
    IInscriptionDepot inscriptions,
    ISessionDepot sessions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public Task<Resultat<InscriptionDto>> ExecuterAsync(Guid inscriptionId, Guid sessionId, CancellationToken ct = default) =>
        uniteDeTravail.EnTransactionAsync<InscriptionDto>(async () =>
        {
            Inscription? inscription = await inscriptions.TrouverAsync(inscriptionId, ct);
            if (inscription is null || !perimetre.Autorise(inscription.SiteId))
            {
                return Erreur.Introuvable("L'inscription");
            }

            if (inscription.SessionId is not Guid actuelleId)
            {
                return Erreur.Conflit("Cette inscription date d'avant les sessions : elle n'a pas de créneau à changer.");
            }

            Session? nouvelle = await sessions.TrouverEtVerrouillerAsync(sessionId, ct);
            if (nouvelle is null || !perimetre.Autorise(nouvelle.SiteId))
            {
                return Erreur.Introuvable("La session");
            }

            Session actuelle = (await sessions.TrouverAsync(actuelleId, ct))!;
            int placesPrises = await inscriptions.CompterPlacesPrisesAsync(nouvelle.Id, ct); // avant de l'y mettre
            inscription.ChangerDeCreneau(actuelle, nouvelle);

            // Le délai des retardataires ne joue pas : l'apprenant suit déjà ce cours.
            if (nouvelle.InscriptionsFermees)
            {
                return Erreur.Conflit("Les inscriptions à cette session sont fermées.");
            }

            if (nouvelle.EstComplete(placesPrises))
            {
                return Erreur.Conflit("Cette session est complète.");
            }

            await uniteDeTravail.SauvegarderAsync(ct);
            return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(inscription, horloge.AujourdHui()));
        }, ct);
}
