using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Plateforme;

/// <summary>Ce qu'un forfait limite.</summary>
public enum RessourceForfait
{
    Etudiants,
    Comptes,
    Emplacements,
    EmailsParMois,
}

/// <param name="Limite">Null : sans limite. Zéro : non compris dans le forfait.</param>
/// <param name="Alerte">
/// Vrai s'il faut prévenir le directeur : 80 % de la limite sont atteints, pour ce qui augmente avec l'activité
/// (étudiants, e-mails). Un centre dont l'unique site est ouvert, ou dont l'équipe est au complet, n'a rien à corriger.
/// </param>
public sealed record UsageForfaitDto(RessourceForfait Ressource, int Utilise, int? Limite, bool Alerte);

/// <summary>
/// Fait respecter le forfait : ce qui dépasserait une limite est refusé avant d'être enregistré. Rien de ce qui existe
/// n'est retiré : un centre passé à un forfait plus petit garde tout, seuls ses ajouts sont refusés.
/// Un centre sans abonnement n'a pas de limite.
/// </summary>
public sealed class LimitesDuForfait(
    ICentreDepot centres, IForfaitDepot forfaits, ICompteurUsage compteur, ICentreCourant courant, TimeProvider horloge)
{
    private const double SeuilAlerte = 0.8;

    /// <summary>Le refus à renvoyer si le centre ne peut plus rien ajouter de cette sorte, sinon null.</summary>
    public async Task<Erreur?> RefusAsync(RessourceForfait ressource, CancellationToken ct)
    {
        if (await ForfaitDuCentreAsync(ct) is not (Guid centreId, Forfait forfait)
            || Limite(forfait.Limites, ressource) is not int limite)
        {
            return null;
        }

        UsageCentre usage = await compteur.CompterAsync(centreId, horloge.AujourdHui(), ct);
        return Utilise(usage, ressource) < limite ? null : Erreur.Conflit(Message(forfait.Nom, ressource, limite));
    }

    /// <summary>Où en est le centre pour chaque limite. Vide : pas d'abonnement, donc pas de limite.</summary>
    public async Task<IReadOnlyList<UsageForfaitDto>> UsageAsync(CancellationToken ct = default)
    {
        if (await ForfaitDuCentreAsync(ct) is not (Guid centreId, Forfait forfait))
        {
            return [];
        }

        UsageCentre usage = await compteur.CompterAsync(centreId, horloge.AujourdHui(), ct);
        return Enum.GetValues<RessourceForfait>()
            .Select(ressource =>
            {
                int utilise = Utilise(usage, ressource);
                int? limite = Limite(forfait.Limites, ressource);
                bool augmente = ressource is RessourceForfait.Etudiants or RessourceForfait.EmailsParMois;
                return new UsageForfaitDto(ressource, utilise, limite, augmente && limite > 0 && utilise >= limite * SeuilAlerte);
            })
            .ToList();
    }

    private async Task<(Guid CentreId, Forfait Forfait)?> ForfaitDuCentreAsync(CancellationToken ct)
    {
        if (courant.CentreId is not Guid id || await centres.TrouverAbonnementAsync(id, ct) is not Abonnement abonnement)
        {
            return null;
        }

        return (id, (await forfaits.ListerAsync(ct)).Single(f => f.Id == abonnement.ForfaitId));
    }

    private static int Utilise(UsageCentre usage, RessourceForfait ressource) => ressource switch
    {
        RessourceForfait.Etudiants => usage.Etudiants,
        RessourceForfait.Comptes => usage.Comptes,
        RessourceForfait.Emplacements => usage.Emplacements,
        _ => usage.EmailsDuMois,
    };

    private static int? Limite(LimitesForfait limites, RessourceForfait ressource) => ressource switch
    {
        RessourceForfait.Etudiants => limites.Etudiants,
        RessourceForfait.Comptes => limites.Comptes,
        RessourceForfait.Emplacements => limites.Emplacements,
        _ => limites.EmailsParMois,
    };

    private static string Message(string forfait, RessourceForfait ressource, int limite)
    {
        if (limite == 0)
        {
            return $"Le forfait {forfait} de votre centre ne comprend pas l'envoi d'e-mails aux apprenants.";
        }

        string s = limite > 1 ? "s" : string.Empty;
        string quoi = ressource switch
        {
            RessourceForfait.Etudiants => $"étudiant{s}",
            RessourceForfait.Comptes => $"compte{s} utilisateur{s}",
            RessourceForfait.Emplacements => $"emplacement{s}",
            _ => $"e-mail{s} par mois",
        };
        return $"Limite atteinte : le forfait {forfait} de votre centre comprend {limite} {quoi}. "
            + "Passez à un forfait supérieur pour continuer.";
    }
}
