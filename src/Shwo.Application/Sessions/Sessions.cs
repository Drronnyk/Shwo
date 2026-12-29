using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Examens;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Sessions;

/// <summary>Ce qui se règle à la création comme à la modification.</summary>
/// <param name="DateFin">Facultative à la création d'un cours : le début plus la durée du niveau.</param>
/// <param name="Places">Null : pas de limite.</param>
/// <param name="JoursRetardAdmis">Au directeur seul. Null : aucun retard admis à la création, inchangé ensuite.</param>
/// <param name="Prix">Le prix d'une préparation, au directeur seul. Null : à fixer plus tard, ou inchangé.</param>
public sealed record ReglagesSession(
    DateOnly DateDebut,
    DateOnly? DateFin = null,
    int? Places = null,
    int? JoursRetardAdmis = null,
    decimal? Prix = null,
    Guid? EnseignantId = null,
    Guid? CreneauId = null,
    IReadOnlyList<DayOfWeek>? Jours = null);

/// <param name="ExamenId">Pour une préparation : elle prend la langue et le niveau de l'examen.</param>
/// <param name="LangueId">Pour un cours, avec le niveau.</param>
public sealed record CreerSessionCommande(
    Guid SiteId, Guid? ExamenId, Guid? LangueId, Niveau? Niveau, ReglagesSession Reglages);

/// <summary>
/// Ouvre une session de cours ou de préparation. Le directeur sur tous les sites, la secrétaire sur le sien ;
/// le délai des retardataires et le prix d'une préparation restent au directeur.
/// </summary>
public sealed class CreerSession(
    ISessionDepot sessions,
    IExamenDepot examens,
    ILangueDepot langues,
    ISiteDepot sites,
    ReglageSession reglage,
    DescriptionSessions description,
    IUniteDeTravail uniteDeTravail,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<SessionDto>> ExecuterAsync(CreerSessionCommande commande, CancellationToken ct = default)
    {
        Site? site = perimetre.Autorise(commande.SiteId) ? await sites.TrouverAsync(commande.SiteId, ct) : null;
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        if (Sites.SiteFerme.Refus(site, "nouvelles sessions") is Erreur ferme)
        {
            return ferme;
        }

        Resultat<Session> creee = commande.ExamenId is Guid examenId
            ? await PreparationAsync(site, examenId, commande.Reglages, ct)
            : await CoursAsync(site, commande, ct);
        if (!creee.EstSucces)
        {
            return creee.Erreur!;
        }

        Session session = creee.Valeur!;
        if (await reglage.AppliquerAsync(session, commande.Reglages, placesPrises: 0, ct) is Erreur refus)
        {
            return refus;
        }

        sessions.Ajouter(session);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<SessionDto>.Succes(await description.UneAsync(session, ct));
    }

    private async Task<Resultat<Session>> PreparationAsync(Site site, Guid examenId, ReglagesSession reglages, CancellationToken ct)
    {
        Examen? examen = await examens.TrouverAsync(examenId, ct);
        if (examen is null)
        {
            return Erreur.Introuvable("L'examen");
        }

        Langue langue = (await langues.TrouverAsync(examen.LangueId, ct))!;
        if (!langue.EstActiveSur(site.Id))
        {
            return Erreur.Invalide($"{langue.Nom} n'est pas ouverte sur le site {site.Nom}.");
        }

        if (reglages.DateFin is not DateOnly fin)
        {
            return Erreur.Invalide("Choisissez la date de fin de la préparation.");
        }

        return Resultat<Session>.Succes(Session.CreerPreparation(site.Id, examen, reglages.DateDebut, fin));
    }

    private async Task<Resultat<Session>> CoursAsync(Site site, CreerSessionCommande commande, CancellationToken ct)
    {
        if (commande.LangueId is not Guid langueId || commande.Niveau is not Niveau niveau)
        {
            return Erreur.Invalide("Choisissez la langue et le niveau du cours, ou l'examen à préparer.");
        }

        Langue? langue = await langues.TrouverAsync(langueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        if (!langue.EstActiveSur(site.Id))
        {
            return Erreur.Invalide($"{langue.Nom} n'est pas ouverte sur le site {site.Nom}.");
        }

        if (langue.DureeEnSemaines(niveau) is not int semaines)
        {
            return Erreur.Invalide($"{langue.Nom} ne propose pas le niveau {niveau}.");
        }

        DateOnly debut = commande.Reglages.DateDebut;
        return Resultat<Session>.Succes(
            Session.CreerCours(site.Id, langue.Id, niveau, debut, commande.Reglages.DateFin ?? debut.AddDays(7 * semaines)));
    }
}

/// <summary>
/// Change les dates, les places, l'enseignant ou l'emploi du temps. Les inscrits suivent les nouvelles dates,
/// et ce qu'ils doivent aussi. Le site, la langue, le niveau et l'examen ne changent plus.
/// </summary>
public sealed class ModifierSession(
    ISessionDepot sessions,
    IInscriptionDepot inscriptions,
    ReglageSession reglage,
    DescriptionSessions description,
    IUniteDeTravail uniteDeTravail,
    IPerimetreUtilisateur perimetre)
{
    public Task<Resultat<SessionDto>> ExecuterAsync(Guid id, ReglagesSession reglages, CancellationToken ct = default) =>
        // Verrouillée : personne ne prend une place pendant qu'on en réduit le nombre ou qu'on déplace les dates.
        uniteDeTravail.EnTransactionAsync<SessionDto>(async () =>
        {
            Session? session = await sessions.TrouverEtVerrouillerAsync(id, ct);
            if (session is null || !perimetre.Autorise(session.SiteId))
            {
                return Erreur.Introuvable("La session");
            }

            IReadOnlyList<Inscription> inscrits = await inscriptions.ListerParSessionAsync(id, ct);
            DateOnly ancienDebut = session.DateDebut;
            int placesPrises = inscrits.Count(i => i.EstOuverte);
            if (await reglage.AppliquerAsync(session, reglages, placesPrises, ct) is Erreur refus)
            {
                return refus;
            }

            foreach (Inscription inscription in inscrits)
            {
                inscription.SuivreSession(session, ancienDebut);
            }

            await uniteDeTravail.SauvegarderAsync(ct);
            return Resultat<SessionDto>.Succes(await description.UneAsync(session, ct));
        }, ct);
}

/// <summary>
/// Vérifie puis applique les réglages d'une session : ce qui est réservé au directeur, l'enseignant et le créneau
/// (ils doivent exister et convenir), les dates et les places.
/// </summary>
public sealed class ReglageSession(IMembrePersonnelDepot personnel, ICreneauDepot creneaux, IPerimetreUtilisateur perimetre)
{
    internal async Task<Erreur?> AppliquerAsync(Session session, ReglagesSession reglages, int placesPrises, CancellationToken ct)
    {
        bool estDirecteur = perimetre.SiteImpose is null;
        if (!estDirecteur && reglages.JoursRetardAdmis is int jours && jours != session.JoursRetardAdmis)
        {
            return Erreur.Interdit("Le délai des retardataires est fixé par le directeur.");
        }

        if (!estDirecteur && reglages.Prix is decimal prix && prix != session.Prix?.Valeur)
        {
            return Erreur.Interdit("Le prix d'une préparation est fixé par le directeur.");
        }

        if (reglages.EnseignantId is Guid enseignantId && enseignantId != session.EnseignantId
            && await RefusEnseignantAsync(session, enseignantId, ct) is Erreur refusEnseignant)
        {
            return refusEnseignant;
        }

        if (reglages.CreneauId is Guid creneauId && creneauId != session.CreneauId)
        {
            Creneau? creneau = await creneaux.TrouverAsync(creneauId, ct);
            if (creneau is null)
            {
                return Erreur.Introuvable("Le créneau");
            }

            if (!creneau.Actif)
            {
                return Erreur.Conflit($"Le créneau « {creneau.Nom} » est retiré : choisissez-en un autre.");
            }
        }

        session.Planifier(reglages.DateDebut, reglages.DateFin ?? session.DateFin, reglages.JoursRetardAdmis ?? session.JoursRetardAdmis);
        session.DefinirPlaces(reglages.Places, placesPrises);
        session.ConfierA(reglages.EnseignantId);
        session.DefinirEmploiDuTemps(reglages.CreneauId, reglages.Jours ?? []);
        if (reglages.Prix is decimal nouveauPrix)
        {
            session.FixerPrix(Montant.Creer(nouveauPrix));
        }

        return null;
    }

    private async Task<Erreur?> RefusEnseignantAsync(Session session, Guid enseignantId, CancellationToken ct)
    {
        MembrePersonnel? membre = await personnel.TrouverAsync(enseignantId, ct);
        if (membre is null || membre.Role != RolePersonnel.Enseignant || membre.SiteId != session.SiteId)
        {
            return Erreur.Introuvable("L'enseignant de ce site");
        }

        if (!membre.Actif)
        {
            return Erreur.Conflit($"{membre.Prenom} {membre.Nom} ne travaille plus au centre.");
        }

        IReadOnlyList<Niveau> niveaux = membre.NiveauxPour(session.LangueId);
        return !membre.LanguesEnseignees.Contains(session.LangueId) || (niveaux.Count > 0 && !niveaux.Contains(session.Niveau))
            ? Erreur.Invalide($"{membre.Prenom} {membre.Nom} n'enseigne pas cette langue à ce niveau.")
            : null;
    }
}

/// <summary>
/// Efface une session créée par erreur, tant qu'elle n'a jamais eu d'inscrit. Dès qu'un dossier la porte, même annulé,
/// elle reste : il en a besoin pour ses dates.
/// </summary>
public sealed class SupprimerSession(
    ISessionDepot sessions, IInscriptionDepot inscriptions, IUniteDeTravail uniteDeTravail, IPerimetreUtilisateur perimetre)
{
    public Task<Resultat<bool>> ExecuterAsync(Guid id, CancellationToken ct = default) =>
        // Verrouillée : personne ne s'y inscrit pendant qu'on vérifie qu'elle est vide.
        uniteDeTravail.EnTransactionAsync<bool>(async () =>
        {
            Session? session = await sessions.TrouverEtVerrouillerAsync(id, ct);
            if (session is null || !perimetre.Autorise(session.SiteId))
            {
                return Erreur.Introuvable("La session");
            }

            if ((await inscriptions.ListerParSessionAsync(id, ct)).Count > 0)
            {
                return Erreur.Conflit("Cette session a déjà eu des inscrits : fermez plutôt ses inscriptions.");
            }

            sessions.Supprimer(session);
            await uniteDeTravail.SauvegarderAsync(ct);
            return Resultat<bool>.Succes(true);
        }, ct);
}

/// <summary>« Fermer les inscriptions » avant l'heure, ou les rouvrir. Les inscrits continuent leur cours.</summary>
public sealed class ChangerInscriptionsSession(
    ISessionDepot sessions, DescriptionSessions description, IUniteDeTravail uniteDeTravail, IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<SessionDto>> ExecuterAsync(Guid id, bool ouvertes, CancellationToken ct = default)
    {
        Session? session = await sessions.TrouverAsync(id, ct);
        if (session is null || !perimetre.Autorise(session.SiteId))
        {
            return Erreur.Introuvable("La session");
        }

        if (ouvertes)
        {
            session.RouvrirInscriptions();
        }
        else
        {
            session.FermerInscriptions();
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<SessionDto>.Succes(await description.UneAsync(session, ct));
    }
}

/// <summary>Les sessions d'un site, de la plus proche à la plus lointaine. La secrétaire voit toujours les siennes.</summary>
public sealed class ListerSessions(
    ISessionDepot sessions, DescriptionSessions description, TimeProvider horloge, IPerimetreUtilisateur perimetre)
{
    /// <param name="avecTerminees">Faux : seulement celles en cours ou à venir.</param>
    public async Task<IReadOnlyList<SessionDto>> ExecuterAsync(Guid? siteId, bool avecTerminees, CancellationToken ct = default)
    {
        Guid? site = perimetre.SiteImpose ?? siteId;
        IReadOnlyList<Session> trouvees = await sessions.ListerAsync(site, avecTerminees ? null : horloge.AujourdHui(), ct);
        return (await description.ToutesAsync(trouvees, site, ct))
            .OrderBy(s => s.Etat == EtatSession.Terminee)
            .ThenBy(s => s.Etat == EtatSession.Terminee ? -s.DateDebut.DayNumber : s.DateDebut.DayNumber)
            .ThenBy(s => s.Niveau)
            .ThenBy(s => s.Creneau?.HeureDebut)
            .ToList();
    }
}

/// <summary>La fiche d'une session, avec ses inscrits par ordre alphabétique (les dossiers terminés en dernier).</summary>
public sealed class ObtenirSession(
    ISessionDepot sessions,
    IInscriptionDepot inscriptions,
    IApprenantDepot apprenants,
    DescriptionSessions description,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<FicheSessionDto>> ExecuterAsync(Guid id, CancellationToken ct = default)
    {
        Session? session = await sessions.TrouverAsync(id, ct);
        if (session is null || !perimetre.Autorise(session.SiteId))
        {
            return Erreur.Introuvable("La session");
        }

        IReadOnlyList<Inscription> dossiers = await inscriptions.ListerParSessionAsync(id, ct);
        Dictionary<Guid, Apprenant> parId = (await apprenants.ListerParIdsAsync(
                dossiers.Select(i => i.ApprenantId).Distinct().ToList(), ct))
            .ToDictionary(a => a.Id);
        DateOnly aujourdHui = horloge.AujourdHui();

        List<InscritDto> inscrits = dossiers
            .Where(i => i.Statut != StatutInscription.Annulee)
            .Select(i => (Dossier: i, Apprenant: parId[i.ApprenantId]))
            .OrderBy(x => x.Dossier.Statut == StatutInscription.Terminee)
            .ThenBy(x => x.Apprenant.Nom, Recherche.OrdreAlphabetique)
            .ThenBy(x => x.Apprenant.Prenom, Recherche.OrdreAlphabetique)
            .Select(x => new InscritDto(
                x.Dossier.Id,
                x.Apprenant.Id,
                x.Apprenant.Nom,
                x.Apprenant.Prenom,
                x.Apprenant.Telephone.Valeur,
                x.Dossier.Statut,
                x.Dossier.DateDebut,
                x.Dossier.ResteAPayer.Valeur,
                x.Dossier.Impayes(aujourdHui).Count > 0,
                x.Apprenant.PhotoModifieeLe))
            .ToList();

        return Resultat<FicheSessionDto>.Succes(new FicheSessionDto(await description.UneAsync(session, ct), inscrits, dossiers.Count == 0));
    }
}
