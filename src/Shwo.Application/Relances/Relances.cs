using Shwo.Application.Abstractions;
using Shwo.Application.Centres;
using Shwo.Application.Common;
using Shwo.Application.Emails;
using Shwo.Application.Plateforme;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Centres;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Relances;

/// <summary>L'e-mail prêt à relire, avant l'envoi.</summary>
/// <param name="RelanceLe">La dernière relance de ce dossier, pour ne pas insister par mégarde. Null : jamais relancé.</param>
public sealed record RelanceDto(string Destinataire, string Objet, string Message, DateTimeOffset? RelanceLe);

/// <param name="Message">Le texte relu, et corrigé au besoin, par la personne qui envoie.</param>
public sealed record EnvoyerRelanceCommande(string? Message);

public sealed record RelanceEnvoyeeDto(DateTimeOffset RelanceLe);

/// <summary>Le dossier à relancer, une fois vérifié qu'on a le droit et une raison de le faire.</summary>
internal sealed record DossierARelancer(Inscription Inscription, Apprenant Apprenant, string Email, IReadOnlyList<SituationEcheance> Retards)
{
    public static async Task<Resultat<DossierARelancer>> TrouverAsync(
        Guid inscriptionId,
        IInscriptionDepot inscriptions,
        IApprenantDepot apprenants,
        IPerimetreUtilisateur perimetre,
        DateOnly aujourdHui,
        CancellationToken ct)
    {
        Inscription? inscription = await inscriptions.TrouverAsync(inscriptionId, ct);
        if (inscription is null || !perimetre.AutoriseApprenant(inscription.ApprenantId, inscription.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        IReadOnlyList<SituationEcheance> retards = inscription.Impayes(aujourdHui);
        if (retards.Count == 0)
        {
            return Erreur.Conflit("Ce dossier n'a plus rien en retard. Actualisez la liste.");
        }

        Apprenant apprenant = (await apprenants.TrouverAsync(inscription.ApprenantId, ct))!;
        return apprenant.Email is string email
            ? Resultat<DossierARelancer>.Succes(new DossierARelancer(inscription, apprenant, email, retards))
            : Erreur.Conflit("Cet apprenant n'a pas d'e-mail. Appelez-le, ou ajoutez son e-mail à sa fiche.");
    }
}

/// <summary>Rédige la relance d'un dossier en retard à partir du texte du centre. Rien n'est envoyé.</summary>
public sealed class PreparerRelance(
    IInscriptionDepot inscriptions,
    IApprenantDepot apprenants,
    ICentreDepot centres,
    ICentreCourant courant,
    IPerimetreUtilisateur perimetre,
    TimeProvider horloge)
{
    public async Task<Resultat<RelanceDto>> ExecuterAsync(Guid inscriptionId, CancellationToken ct = default)
    {
        Resultat<DossierARelancer> trouve = await DossierARelancer.TrouverAsync(
            inscriptionId, inscriptions, apprenants, perimetre, horloge.AujourdHui(), ct);
        if (!trouve.EstSucces)
        {
            return trouve.Erreur!;
        }

        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        DossierARelancer dossier = trouve.Valeur!;
        string message = TexteRelance.Remplir(
            TexteRelance.Du(centre),
            dossier.Apprenant.Prenom,
            dossier.Retards.Sum(r => r.ResteAPayer.Valeur),
            TexteRelance.Motif(dossier.Retards.Select(r => r.Echeance.Type)),
            centre.Nom);

        return Resultat<RelanceDto>.Succes(new RelanceDto(
            dossier.Email, EnvoyerRelance.Objet(centre), message, dossier.Inscription.RelanceLe));
    }
}

/// <summary>
/// Envoie la relance au nom du centre, puis la note sur le dossier. Si l'e-mail ne part pas,
/// le dossier n'est pas noté relancé : la liste des impayés dirait le contraire de la réalité.
/// </summary>
public sealed class EnvoyerRelance(
    IInscriptionDepot inscriptions,
    IApprenantDepot apprenants,
    ICentreDepot centres,
    ICentreCourant courant,
    IPerimetreUtilisateur perimetre,
    IEnvoyeurEmail envoyeur,
    IUniteDeTravail uniteDeTravail,
    LimitesDuForfait limites,
    TimeProvider horloge)
{
    /// <summary>Plus que le modèle du centre : le prénom, le montant et une phrase ajoutée doivent y tenir.</summary>
    public const int LongueurMaxMessage = 2000;

    public async Task<Resultat<RelanceEnvoyeeDto>> ExecuterAsync(
        Guid inscriptionId, EnvoyerRelanceCommande commande, CancellationToken ct = default)
    {
        string message = commande.Message?.Trim() ?? string.Empty;
        if (message.Length is 0 or > LongueurMaxMessage)
        {
            return Erreur.Invalide($"Écrivez un message de {LongueurMaxMessage} caractères au plus.");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        Resultat<DossierARelancer> trouve = await DossierARelancer.TrouverAsync(
            inscriptionId, inscriptions, apprenants, perimetre, aujourdHui, ct);
        if (!trouve.EstSucces)
        {
            return trouve.Erreur!;
        }

        Centre? centre = await CentreDeLaPersonne.TrouverAsync(centres, courant, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        if (await limites.RefusAsync(RessourceForfait.EmailsParMois, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        DossierARelancer dossier = trouve.Valeur!;
        if (!await envoyeur.EnvoyerAsync(
            ModelesEmail.Relance(dossier.Email, Objet(centre), message, centre.Nom, centre.Email), ct))
        {
            return Erreur.Conflit("L'e-mail n'a pas pu partir. Réessayez dans un instant.");
        }

        DateTimeOffset maintenant = horloge.GetUtcNow();
        dossier.Inscription.NoterRelance(maintenant, aujourdHui);
        centre.CompterEmail(aujourdHui);
        // L'e-mail est parti : fermer la page maintenant ne doit pas faire perdre la trace de l'envoi.
        await uniteDeTravail.SauvegarderAsync(CancellationToken.None);
        return Resultat<RelanceEnvoyeeDto>.Succes(new RelanceEnvoyeeDto(maintenant));
    }

    internal static string Objet(Centre centre) => $"{centre.Nom} : un paiement est en attente";
}
