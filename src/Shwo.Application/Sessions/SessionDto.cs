using Shwo.Application.Abstractions;
using Shwo.Application.Calendrier;
using Shwo.Application.Common;
using Shwo.Domain.Calendrier;
using Shwo.Domain.Examens;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;

namespace Shwo.Application.Sessions;

public enum EtatSession
{
    AVenir,
    EnCours,
    Terminee,
}

/// <summary>Une session telle qu'on la lit au guichet : quoi, quand, avec qui, à quel prix, et s'il reste de la place.</summary>
/// <param name="Examen">Pour une préparation : le nom de l'examen.</param>
/// <param name="PlacesPrises">Les inscriptions actives et suspendues.</param>
/// <param name="Prix">Le prix du niveau dans ce site, ou celui de la préparation. Null : pas encore fixé.</param>
/// <param name="Jours">Du lundi au dimanche ; vide tant qu'ils ne sont pas choisis.</param>
/// <param name="Refus">Pourquoi on ne peut pas s'y inscrire aujourd'hui ; null si c'est possible.</param>
/// <param name="JoursFermes">Les jours fériés et fermetures qui tombent sur un de ses cours. Ils ne changent pas ses dates.</param>
public sealed record SessionDto(
    Guid Id,
    Guid SiteId,
    TypeSession Type,
    Guid LangueId,
    Niveau Niveau,
    Guid? ExamenId,
    string? Examen,
    DateOnly DateDebut,
    DateOnly DateFin,
    EtatSession Etat,
    int? Places,
    int PlacesPrises,
    int JoursRetardAdmis,
    DateOnly DernierJourInscription,
    decimal? Prix,
    Guid? EnseignantId,
    string? Enseignant,
    CreneauDto? Creneau,
    IReadOnlyList<DayOfWeek> Jours,
    bool InscriptionsFermees,
    string? Refus,
    IReadOnlyList<JourFermeDto> JoursFermes);

/// <summary>Un inscrit de la session, avec ce qu'il doit encore.</summary>
public sealed record InscritDto(
    Guid InscriptionId,
    Guid ApprenantId,
    string Nom,
    string Prenom,
    string Telephone,
    StatutInscription Statut,
    DateOnly DateDebut,
    decimal ResteAPayer,
    bool EnRetard,
    DateTimeOffset? PhotoModifieeLe);

/// <param name="Supprimable">Elle n'a jamais eu d'inscrit, même annulé : on peut encore l'effacer.</param>
public sealed record FicheSessionDto(SessionDto Session, IReadOnlyList<InscritDto> Inscrits, bool Supprimable);

/// <summary>
/// Complète les sessions avec ce qui vit ailleurs : le nom de l'examen, de l'enseignant et du créneau, le prix du niveau
/// et les places prises. Une lecture par table, quel que soit le nombre de sessions.
/// </summary>
public sealed class DescriptionSessions(
    IExamenDepot examens,
    ICreneauDepot creneaux,
    IMembrePersonnelDepot personnel,
    ITarifDepot tarifs,
    IInscriptionDepot inscriptions,
    IJourFermeDepot joursFermes,
    TimeProvider horloge)
{
    public async Task<SessionDto> UneAsync(Session session, CancellationToken ct) =>
        (await ToutesAsync([session], session.SiteId, ct))[0];

    public async Task<IReadOnlyList<SessionDto>> ToutesAsync(IReadOnlyList<Session> sessions, Guid? siteId, CancellationToken ct)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        Dictionary<Guid, string> nomsExamens = (await examens.ListerAsync(ct)).ToDictionary(e => e.Id, e => e.Nom);
        Dictionary<Guid, CreneauDto> parCreneau = (await creneaux.ListerAsync(ct)).ToDictionary(c => c.Id, CreneauDto.Depuis);
        Dictionary<Guid, string> nomsEnseignants = (await personnel.ListerParSiteAsync(null, ct))
            .ToDictionary(m => m.Id, m => $"{m.Prenom} {m.Nom}");
        Dictionary<(Guid, Guid, Niveau), decimal> grille = (await tarifs.ListerAsync(ct))
            .ToDictionary(t => (t.LangueId, t.SiteId, t.Niveau), t => t.Prix.Valeur);
        IReadOnlyDictionary<Guid, int> prises = await inscriptions.PlacesPrisesAsync(siteId, ct);

        IReadOnlyList<JourFerme> fermetures = await joursFermes.ListerAsync(ct);

        return sessions.Select(Decrire).ToList();

        SessionDto Decrire(Session s)
        {
            int placesPrises = prises.GetValueOrDefault(s.Id);
            decimal? prix = s.Type == TypeSession.Preparation
                ? s.Prix?.Valeur
                : grille.TryGetValue((s.LangueId, s.SiteId, s.Niveau), out decimal duNiveau) ? duNiveau : null;
            string? refus = s.RefusInscription(aujourdHui, placesPrises)
                ?? (prix is null ? "Ce niveau n'a pas encore de prix sur ce site. Il se fixe dans la page Langues." : null);

            return new SessionDto(
                s.Id,
                s.SiteId,
                s.Type,
                s.LangueId,
                s.Niveau,
                s.ExamenId,
                s.ExamenId is Guid e ? nomsExamens.GetValueOrDefault(e) : null,
                s.DateDebut,
                s.DateFin,
                aujourdHui < s.DateDebut ? EtatSession.AVenir : aujourdHui < s.DateFin ? EtatSession.EnCours : EtatSession.Terminee,
                s.Places,
                placesPrises,
                s.JoursRetardAdmis,
                s.DernierJourInscription,
                prix,
                s.EnseignantId,
                s.EnseignantId is Guid m ? nomsEnseignants.GetValueOrDefault(m) : null,
                s.CreneauId is Guid c ? parCreneau.GetValueOrDefault(c) : null,
                s.Jours,
                s.InscriptionsFermees,
                refus,
                fermetures.Where(f => f.Touche(s)).Select(JourFermeDto.Depuis).ToList());
        }
    }
}
