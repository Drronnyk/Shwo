using System.Globalization;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Emails;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Plateforme;

/// <param name="Debut">Le premier jour couvert.</param>
/// <param name="Fin">L'échéance : l'accès se ferme ce jour-là si l'abonnement n'est pas renouvelé.</param>
public sealed record SaisieAbonnement(Guid ForfaitId, DateOnly Debut, DateOnly Fin);

/// <summary>
/// Donne un abonnement à un centre, ou remplace le sien : changement de forfait, correction d'une date, mois offert.
/// Une facture à payer qui n'y correspond plus est annulée, et remplacée si l'échéance est proche.
/// </summary>
public sealed class DefinirAbonnement(
    IPlateformeDepot plateforme, IForfaitDepot forfaits, IFactureDepot factures, IUniteDeTravail uniteDeTravail,
    SignalAcces signal, TimeProvider horloge)
{
    public async Task<Resultat<CentrePlateformeDto>> ExecuterAsync(Guid centreId, SaisieAbonnement saisie, CancellationToken ct = default)
    {
        Centre? centre = await plateforme.TrouverCentreAsync(centreId, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        if (await ReglesAbonnements.ForfaitInconnuAsync(forfaits, saisie, ct) is Erreur inconnu)
        {
            return inconnu;
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        List<Forfait> catalogue = await forfaits.ListerAsync(ct);
        centre.Abonner(Abonnement.Creer(saisie.ForfaitId, saisie.Debut, saisie.Fin));
        await EmissionFacture.AnnulerPerimeesAsync(factures, centre, catalogue, ct);
        await EmissionFacture.EmettreSiDueAsync(factures, centre, catalogue, aujourdHui, ct);
        await uniteDeTravail.SauvegarderAsync(ct);
        signal.Signaler(centreId);

        CentrePlateformeDto apres = (await plateforme.ListerCentresAsync(aujourdHui, ct)).Single(c => c.Id == centreId);
        return Resultat<CentrePlateformeDto>.Succes(apres);
    }
}

/// <summary>L'abonnement du centre de la personne connectée, pour la cloche du directeur. Null : le centre n'en a pas.</summary>
public sealed class ObtenirAbonnement(ICentreDepot centres, IForfaitDepot forfaits, ICentreCourant courant, TimeProvider horloge)
{
    public async Task<AbonnementDto?> ExecuterAsync(CancellationToken ct = default)
    {
        Abonnement? abonnement = courant.CentreId is Guid id ? await centres.TrouverAbonnementAsync(id, ct) : null;
        return abonnement is null
            ? null
            : AbonnementDto.Depuis(abonnement, await forfaits.ListerAsync(ct), horloge.AujourdHui());
    }
}

/// <summary>
/// Dit si le centre de la personne connectée a encore accès à Shwo. Bloqué par l'administrateur, tout se ferme sur-le-champ.
/// À l'échéance, tout se ferme jusqu'au
/// renouvellement. Les données ne bougent pas. Un centre sans abonnement, ou dont l'abonnement n'a pas commencé, garde son accès.
/// </summary>
public sealed class VerifierAbonnement(ICentreDepot centres, ICentreCourant courant, TimeProvider horloge)
{
    public async Task<Erreur?> ExecuterAsync(CancellationToken ct = default)
    {
        AccesCentre? acces = courant.CentreId is Guid id ? await centres.TrouverAccesAsync(id, ct) : null;
        if (acces is { Actif: false })
        {
            return Erreur.CentreSuspendu("L'accès de votre centre à Shwo est suspendu.");
        }

        Abonnement? abonnement = acces?.Abonnement;
        return abonnement?.EtatLe(horloge.AujourdHui()) == EtatAbonnement.Termine
            ? Erreur.AbonnementTermine($"L'abonnement de votre centre à Shwo a pris fin le {abonnement.Fin.EnFrancais()}.")
            : null;
    }
}

/// <summary>
/// Prévient par e-mail les directeurs des centres dont l'échéance approche : à sept jours, à trois jours et la veille.
/// On peut l'appeler aussi souvent qu'on veut : ce qui est parti ne repart pas, ce qui a été manqué est rattrapé.
/// </summary>
public sealed class RappelerAbonnements(
    IPlateformeDepot plateforme,
    IForfaitDepot forfaits,
    IFactureDepot factures,
    IEnvoyeurEmail emails,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge)
{
    /// <returns>Le nombre de centres prévenus.</returns>
    public async Task<int> ExecuterAsync(CancellationToken ct = default)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        List<Centre> centres = (await plateforme.ListerCentresFinissantAsync(
                aujourdHui, aujourdHui.AddDays(Abonnement.JoursAvantPremierRappel), ct))
            .FindAll(c => c.RappelAEnvoyer(aujourdHui));
        if (centres.Count == 0)
        {
            return 0;
        }

        List<Forfait> catalogue = await forfaits.ListerAsync(ct);
        string? consignes = (await factures.TrouverEmetteurAsync(ct))?.ConsignesPaiement;
        int prevenus = 0;
        foreach (Centre centre in centres)
        {
            AbonnementDto abonnement = AbonnementDto.Depuis(centre.Abonnement, catalogue, aujourdHui)!;
            Facture? facture = (await factures.ListerAsync(centre.Id, ct))
                .Select(f => f.Facture)
                .FirstOrDefault(f => f.Statut == StatutFacture.APayer && f.Echeance == abonnement.Fin);
            bool recu = false;
            foreach (string directeur in await plateforme.ListerEmailsDirecteursAsync(centre.Id, ct))
            {
                recu |= await emails.EnvoyerAsync(ModelesEmail.FinAbonnement(directeur, centre.Nom, abonnement, facture, consignes), ct);
            }

            if (!recu)
            {
                continue; // personne à prévenir, ou envoi refusé : on réessaiera au prochain passage
            }

            // Enregistré centre par centre : un arrêt en cours de route ne fait pas repartir les rappels déjà envoyés.
            centre.NoterRappelEnvoye(aujourdHui);
            await uniteDeTravail.SauvegarderAsync(ct);
            prevenus++;
        }

        return prevenus;
    }
}

internal static class ReglesAbonnements
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>Un forfait masqué convient : l'administrateur peut le réserver à un centre sans l'afficher au public.</summary>
    public static async Task<Erreur?> ForfaitInconnuAsync(IForfaitDepot forfaits, SaisieAbonnement? saisie, CancellationToken ct) =>
        saisie is not null && (await forfaits.ListerAsync(ct)).Exists(f => f.Id == saisie.ForfaitId)
            ? null
            : Erreur.Invalide("Choisissez le forfait du centre.");

    /// <summary>« 31 janvier 2027 »</summary>
    public static string EnFrancais(this DateOnly date) => date.ToString("d MMMM yyyy", Francais);
}
