using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Inscriptions;

/// <summary>
/// US-07 : suspendre, reprendre ou terminer une inscription.
/// Avant chaque changement, on facture les mois déjà commencés : une suspension ne doit pas
/// effacer une mensualité qui était due avant elle.
/// </summary>
public sealed class ChangerStatutInscription(
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public Task<Resultat<InscriptionDto>> SuspendreAsync(Guid id, CancellationToken ct = default) =>
        AppliquerAsync(id, (inscription, aujourdHui) =>
        {
            inscription.GenererEcheancesJusquAu(aujourdHui);
            inscription.Suspendre();
        }, ct);

    /// <summary>La reprise se fait à la date du jour.</summary>
    public Task<Resultat<InscriptionDto>> ReprendreAsync(Guid id, CancellationToken ct = default) =>
        AppliquerAsync(id, (inscription, aujourdHui) => inscription.Reprendre(aujourdHui), ct);

    /// <param name="dateFin">Facultative : par défaut, aujourd'hui. Une date passée est acceptée
    /// (l'apprenant a arrêté sans prévenir) ; les mois après cette date ne sont pas facturés.</param>
    public Task<Resultat<InscriptionDto>> TerminerAsync(Guid id, DateOnly? dateFin, CancellationToken ct = default) =>
        AppliquerAsync(id, (inscription, aujourdHui) =>
        {
            DateOnly fin = dateFin ?? aujourdHui;
            inscription.GenererEcheancesJusquAu(fin < aujourdHui ? fin : aujourdHui);
            inscription.Terminer(fin);
        }, ct);

    private async Task<Resultat<InscriptionDto>> AppliquerAsync(
        Guid id,
        Action<Inscription, DateOnly> operation,
        CancellationToken ct)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(id, ct);
        // Une inscription d'un autre site est traitée comme inexistante.
        if (inscription is null || !perimetre.Autorise(inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        operation(inscription, aujourdHui);

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<InscriptionDto>.Succes(InscriptionDto.Depuis(inscription, aujourdHui));
    }
}
