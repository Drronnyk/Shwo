using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Apprenants;

/// <summary>Où chercher le texte tapé : partout, ou dans un seul champ.</summary>
public enum ChampRecherche
{
    Tout,
    Nom,
    Telephone,
    Email,
}

/// <summary>Où en est l'apprenant, d'un coup d'œil.</summary>
public enum SituationApprenant
{
    /// <summary>Au moins une inscription en cours, et aucun retard de paiement.</summary>
    Inscrit,

    /// <summary>Des frais impayés 7 jours après le début, ou un solde du niveau dû après la fin du niveau.</summary>
    EnRetard,

    /// <summary>Aucune inscription en cours (jamais inscrit, ou toutes terminées) et aucun retard.</summary>
    SansInscription,

    /// <summary>Une personne qui a seulement acheté au comptoir. Elle ne compte pas parmi les apprenants.</summary>
    Client,

    /// <summary>Retiré de la liste. Seul le directeur le retrouve, en filtrant sur cette situation.</summary>
    Archive,
}

/// <param name="SiteId">Le site voulu. Une secrétaire ou un enseignant reçoit toujours le sien.</param>
/// <param name="Texte">Facultatif : le texte cherché (nom, prénom, téléphone ou e-mail).</param>
/// <param name="Page">À partir de 1. Au-delà de la dernière page, on renvoie la dernière.</param>
/// <param name="Taille">15, 25 ou 50. Toute autre valeur donne 15.</param>
public sealed record ListerApprenantsRequete(
    Guid? SiteId,
    string? Texte = null,
    ChampRecherche Champ = ChampRecherche.Tout,
    SituationApprenant? Situation = null,
    Guid? LangueId = null,
    int Page = 1,
    int Taille = 15);

/// <summary>Une inscription en cours : la langue et le niveau suivis.</summary>
public sealed record FormationEnCoursDto(Guid InscriptionId, Guid LangueId, Niveau Niveau, string? Examen = null);

/// <summary>Une ligne de la liste : l'identité, les formations en cours et la situation de paiement.</summary>
/// <param name="ResteAPayer">Tout ce qui reste dû, toutes inscriptions confondues.</param>
public sealed record LigneApprenantDto(
    Guid Id,
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    Guid SiteId,
    IReadOnlyList<FormationEnCoursDto> Formations,
    SituationApprenant Situation,
    decimal ResteAPayer,
    DateTimeOffset? PhotoModifieeLe);

/// <summary>Les chiffres du site entier, quels que soient la recherche et les filtres. Les clients n'y comptent pas.</summary>
public sealed record IndicateursApprenantsDto(int Total, int Inscrits, int EnRetard, int SansInscription);

/// <param name="TotalFiltre">Le nombre d'apprenants qui répondent à la recherche et aux filtres.</param>
public sealed record PageApprenantsDto(
    IReadOnlyList<LigneApprenantDto> Apprenants,
    int Page,
    int Taille,
    int TotalFiltre,
    int NombreDePages,
    IndicateursApprenantsDto Indicateurs);

/// <summary>
/// La liste des apprenants et des clients d'un site, page par page, avec recherche, filtres et indicateurs.
/// </summary>
/// <remarks>
/// Le calcul se fait en mémoire : il faut les inscriptions de chacun pour connaître sa situation, et ce
/// calcul (échéances, retards) vit dans le domaine, pas en SQL. Un site compte quelques centaines
/// d'apprenants : deux requêtes et un tri en mémoire restent instantanés. Au-delà de quelques milliers,
/// on rangerait la situation dans une table tenue à jour par la tâche quotidienne.
/// </remarks>
public sealed class ListerApprenants(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public static readonly IReadOnlyList<int> TaillesPermises = Pagination.TaillesPermises;

    public async Task<PageApprenantsDto> ExecuterAsync(ListerApprenantsRequete requete, CancellationToken ct = default)
    {
        Guid? siteId = perimetre.SiteImpose ?? requete.SiteId;
        DateOnly aujourdHui = horloge.AujourdHui();

        IReadOnlyList<Apprenant> duSite = await apprenants.ListerParSiteAsync(siteId, ct);
        ILookup<Guid, Inscription> inscriptionsParApprenant = (await inscriptions.ListerParSiteAsync(siteId, ct))
            .ToLookup(i => i.ApprenantId);

        List<LigneApprenantDto> lignes = Lignes(duSite, inscriptionsParApprenant, aujourdHui);

        IndicateursApprenantsDto indicateurs = new(
            lignes.Count(l => l.Situation != SituationApprenant.Client),
            lignes.Count(l => l.Formations.Count > 0),
            lignes.Count(l => l.Situation == SituationApprenant.EnRetard),
            lignes.Count(l => l.Situation == SituationApprenant.SansInscription));

        // Les archivés ne se mêlent jamais aux autres : on ne les lit que sur demande, et pour le directeur seul.
        if (requete.Situation == SituationApprenant.Archive)
        {
            lignes = perimetre.SiteImpose is null
                ? Lignes(await apprenants.ListerArchivesAsync(siteId, ct), inscriptionsParApprenant, aujourdHui)
                : [];
        }

        List<LigneApprenantDto> filtrees = lignes
            .Where(l => Correspond(l, requete.Texte, requete.Champ))
            .Where(l => requete.Situation is null || l.Situation == requete.Situation)
            .Where(l => requete.LangueId is null || l.Formations.Any(f => f.LangueId == requete.LangueId))
            .ToList();

        int taille = Pagination.Taille(requete.Taille);
        int nombreDePages = (int)Math.Ceiling(filtrees.Count / (double)taille);
        int page = Math.Clamp(requete.Page, 1, Math.Max(1, nombreDePages));

        return new PageApprenantsDto(
            filtrees.Skip((page - 1) * taille).Take(taille).ToList(),
            page,
            taille,
            filtrees.Count,
            nombreDePages,
            indicateurs);
    }

    private static List<LigneApprenantDto> Lignes(
        IReadOnlyList<Apprenant> personnes, ILookup<Guid, Inscription> inscriptions, DateOnly aujourdHui) =>
        personnes
            .Select(a => VersLigne(a, inscriptions[a.Id], aujourdHui))
            .OrderBy(l => l.Nom, Recherche.OrdreAlphabetique)
            .ThenBy(l => l.Prenom, Recherche.OrdreAlphabetique)
            .ToList();

    private static LigneApprenantDto VersLigne(Apprenant apprenant, IEnumerable<Inscription> sesInscriptions, DateOnly aujourdHui)
    {
        List<Inscription> liste = sesInscriptions.ToList();
        List<FormationEnCoursDto> enCours = liste
            .Where(i => i.EstEnCours(aujourdHui))
            .OrderByDescending(i => i.DateDebut)
            .Select(i => new FormationEnCoursDto(i.Id, i.LangueId, i.Niveau, i.Examen))
            .ToList();

        bool enRetard = liste.Any(i => i.Impayes(aujourdHui).Count > 0);
        SituationApprenant situation = apprenant.EstArchive ? SituationApprenant.Archive
            : apprenant.EstClient ? SituationApprenant.Client
            : enRetard ? SituationApprenant.EnRetard
            : enCours.Count > 0 ? SituationApprenant.Inscrit
            : SituationApprenant.SansInscription;

        return new LigneApprenantDto(
            apprenant.Id,
            apprenant.Nom,
            apprenant.Prenom,
            apprenant.Telephone.Valeur,
            apprenant.Email,
            apprenant.SiteId,
            enCours,
            situation,
            liste.Sum(i => i.ResteAPayer.Valeur),
            apprenant.PhotoModifieeLe);
    }

    /// <summary>Sans accents ni majuscules pour les noms ; chiffres seuls pour le téléphone (« 677 12 »).</summary>
    private static bool Correspond(LigneApprenantDto ligne, string? texte, ChampRecherche champ)
    {
        string cherche = texte?.Trim() ?? string.Empty;
        if (cherche.Length == 0)
        {
            return true;
        }

        bool parNom = Recherche.ParNom(ligne.Nom, ligne.Prenom, cherche);
        bool parTelephone = Recherche.ParTelephone(ligne.Telephone, cherche);
        bool parEmail = ligne.Email is not null && Recherche.Contient(ligne.Email, cherche);

        return champ switch
        {
            ChampRecherche.Nom => parNom,
            ChampRecherche.Telephone => parTelephone,
            ChampRecherche.Email => parEmail,
            _ => parNom || parTelephone || parEmail,
        };
    }
}
