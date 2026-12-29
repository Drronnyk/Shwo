using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Documents;
using Shwo.Domain.Examens;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Inscriptions;

/// <param name="DateArrivee">
/// Au directeur seul, pour saisir après coup une inscription faite sur papier : le jour où l'apprenant est arrivé.
/// Par défaut, aujourd'hui.
/// </param>
public sealed record InscrireApprenantCommande(Guid ApprenantId, Guid SessionId, DateOnly? DateArrivee = null);

/// <summary>
/// US-06 : la secrétaire inscrit un apprenant à une session de son site : un cours, ou la préparation d'un examen.
/// La session donne les dates. Le prix d'un cours vient de la grille du site et ses frais de la langue ; celui d'une
/// préparation vient de la session, sans frais. Tout est copié : l'inscription ne bouge plus si les prix changent ensuite.
/// </summary>
public sealed class InscrireApprenant(
    IApprenantDepot apprenants,
    ISessionDepot sessions,
    IExamenDepot examens,
    ILangueDepot langues,
    ITarifDepot tarifs,
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ISiteDepot sites,
    IDocumentDepot documents,
    LimitesDuForfait limites)
{
    public Task<Resultat<Guid>> ExecuterAsync(InscrireApprenantCommande commande, CancellationToken ct = default) =>
        uniteDeTravail.EnTransactionAsync<Guid>(async () =>
        {
            Apprenant? apprenant = await apprenants.TrouverAsync(commande.ApprenantId, ct);
            if (apprenant is null || !perimetre.Autorise(apprenant.SiteId))
            {
                return Erreur.Introuvable("L'apprenant");
            }

            // Un client qui s'inscrit devient un apprenant : mêmes exigences que pour en enregistrer un nouveau.
            if (apprenant.EstClient)
            {
                if (!apprenant.FicheComplete)
                {
                    return Erreur.Conflit(
                        $"Complétez d'abord la fiche de {apprenant.Prenom} {apprenant.Nom} : la pièce d'identité et la date de naissance.");
                }

                if (await limites.RefusAsync(RessourceForfait.Etudiants, ct) is Erreur limiteAtteinte)
                {
                    return limiteAtteinte;
                }
            }

            Resultat<Inscription> preparee = await PreparerAsync(apprenant, commande.SessionId, commande.DateArrivee, null, ct);
            if (!preparee.EstSucces)
            {
                return preparee.Erreur!;
            }

            apprenant.DevenirApprenant();
            inscriptions.Ajouter(preparee.Valeur!);
            await uniteDeTravail.SauvegarderAsync(ct);
            return Resultat<Guid>.Succes(preparee.Valeur!.Id);
        }, ct);

    /// <summary>
    /// Vérifie la session, la place et le prix, puis construit l'inscription, sans l'enregistrer : le passage au niveau
    /// suivant s'en sert pour tout sauvegarder d'un coup avec la fin de l'ancien niveau. À appeler dans une transaction :
    /// la session reste verrouillée jusqu'à l'enregistrement, pour que deux guichets ne prennent pas la même place.
    /// </summary>
    /// <param name="frais">Null : les frais d'inscription de la langue. Zéro : aucun (le niveau suivant d'une même langue).</param>
    /// <param name="attendu">Pour le niveau suivant : la langue et le niveau que la session doit avoir.</param>
    internal async Task<Resultat<Inscription>> PreparerAsync(
        Apprenant apprenant, Guid sessionId, DateOnly? dateArrivee, Montant? frais, CancellationToken ct,
        (Guid LangueId, Niveau Niveau)? attendu = null)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        DateOnly arrivee = dateArrivee ?? aujourdHui;
        if (arrivee != aujourdHui && perimetre.SiteImpose is not null)
        {
            return Erreur.Interdit("Seul le directeur peut dater une inscription d'un autre jour.");
        }

        if (arrivee > aujourdHui)
        {
            return Erreur.Invalide("Le jour d'arrivée ne peut pas être dans le futur.");
        }

        Session? session = await sessions.TrouverEtVerrouillerAsync(sessionId, ct);
        if (session is null || session.SiteId != apprenant.SiteId)
        {
            return Erreur.Introuvable("La session, sur le site de l'apprenant,");
        }

        if (attendu is not null && (session.Type != TypeSession.Cours || (session.LangueId, session.Niveau) != attendu))
        {
            return Erreur.Invalide($"Choisissez une session de cours de niveau {attendu.Value.Niveau}, dans la même langue.");
        }

        // Un site fermé garde ses inscriptions en cours, mais n'en prend plus de nouvelles (niveau suivant compris).
        Site? site = await sites.TrouverAsync(apprenant.SiteId, ct);
        if (site is not null && Sites.SiteFerme.Refus(site, "nouvelles inscriptions") is Erreur ferme)
        {
            return ferme;
        }

        Langue langue = (await langues.TrouverAsync(session.LangueId, ct))!;
        if (!langue.EstActiveSur(session.SiteId))
        {
            return Erreur.Invalide($"{langue.Nom} n'est plus ouverte sur le site de l'apprenant.");
        }

        List<Inscription> enCours = (await inscriptions.ListerParApprenantAsync(apprenant.Id, ct))
            .Where(i => i.Statut != StatutInscription.Terminee)
            .ToList();
        if (enCours.Any(i => i.SessionId == session.Id))
        {
            return Erreur.Conflit($"{apprenant.Prenom} {apprenant.Nom} est déjà inscrit à cette session.");
        }

        // Un même niveau ne se suit pas deux fois en parallèle ; une préparation d'examen à côté d'un cours, si.
        if (session.Type == TypeSession.Cours
            && enCours.Any(i => i.Examen is null && (i.LangueId, i.Niveau) == (session.LangueId, session.Niveau)))
        {
            return Erreur.Conflit(
                $"{apprenant.Prenom} {apprenant.Nom} suit déjà un cours de {langue.Nom} {session.Niveau} : terminez-le d'abord.");
        }

        int placesPrises = await inscriptions.CompterPlacesPrisesAsync(session.Id, ct);
        if (session.RefusInscription(arrivee, placesPrises) is string refus)
        {
            return Erreur.Conflit(refus);
        }

        if (session.Type == TypeSession.Preparation)
        {
            Examen examen = (await examens.TrouverAsync(session.ExamenId!.Value, ct))!;
            return Resultat<Inscription>.Succes(Inscription.CreerPourPreparation(apprenant.Id, session, examen, arrivee));
        }

        Tarif? tarif = await tarifs.TrouverAsync(langue.Id, session.SiteId, session.Niveau, ct);
        if (tarif is null)
        {
            return Erreur.Invalide(
                $"{langue.Nom} {session.Niveau} n'a pas encore de prix sur ce site. Il se fixe dans la page Langues.");
        }

        Inscription inscription = Inscription.CreerPourCours(apprenant.Id, session, tarif, frais ?? langue.FraisInscription, arrivee);
        foreach (Guid documentId in langue.LivresCompris(session.Niveau))
        {
            // Un livre retiré du catalogue n'est plus promis aux nouveaux inscrits.
            if (await documents.TrouverAsync(documentId, ct) is Document { Actif: true } livre)
            {
                inscription.ComprendreLivre(livre.Id, livre.Titre);
            }
        }

        return Resultat<Inscription>.Succes(inscription);
    }
}
