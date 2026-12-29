using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Inscriptions;

/// <summary>Les vues du registre, une par indicateur (plus les terminées).</summary>
public enum VueInscriptions
{
    EnCours,

    /// <summary>La date de fin est passée : à terminer, à solder ou à passer au niveau suivant.</summary>
    NiveauFini,
    Suspendues,
    FinissentBientot,
    PretesPourNiveauSuivant,
    EnRetard,
    Terminees,
    Annulees,
}

/// <param name="SiteId">Le site voulu. Une secrétaire reçoit toujours le sien.</param>
/// <param name="Texte">Facultatif : le nom, le prénom ou un morceau du téléphone de l'apprenant.</param>
/// <param name="Vue">Facultative : une seule catégorie d'inscriptions. Sans vue, tout le site.</param>
/// <param name="Taille">15, 25 ou 50. Toute autre valeur donne 15.</param>
public sealed record ListerInscriptionsRequete(
    Guid? SiteId,
    string? Texte = null,
    VueInscriptions? Vue = null,
    Guid? LangueId = null,
    Niveau? Niveau = null,
    int Page = 1,
    int Taille = 15);

/// <summary>Une ligne du registre : qui suit quel cours, où il en est, et où en est l'argent.</summary>
/// <param name="EnRetard">Des frais impayés 7 jours après le début, ou un solde dû après la fin du niveau.</param>
/// <param name="NiveauSuivant">Le niveau d'après dans le CECRL ; null après le C2.</param>
/// <param name="PretePourNiveauSuivant">Niveau fini et soldé : « Débuter le niveau suivant » est proposé.</param>
/// <param name="AvanceRecue">La part de TotalPaye venue du niveau d'avant, donc encaissée ailleurs.</param>
/// <param name="Examen">Pour une préparation : le nom de l'examen. Null pour un cours.</param>
public sealed record LigneInscriptionDto(
    Guid InscriptionId,
    Guid ApprenantId,
    string Nom,
    string Prenom,
    string Telephone,
    Guid LangueId,
    Niveau Niveau,
    StatutInscription Statut,
    DateOnly DateDebut,
    DateOnly DateFinNiveau,
    DateOnly? DateFin,
    decimal TotalDu,
    decimal TotalPaye,
    decimal ResteAPayer,
    bool EnRetard,
    Niveau? NiveauSuivant,
    bool PretePourNiveauSuivant,
    DateTimeOffset? PhotoModifieeLe,
    string? Examen = null,
    bool NiveauFini = false,
    decimal AvanceRecue = 0m);

/// <summary>Les chiffres du site entier, quels que soient la recherche et les filtres.</summary>
public sealed record IndicateursInscriptionsDto(
    int EnCours, int Suspendues, int FinissentBientot, int PretesPourNiveauSuivant, int EnRetard);

public sealed record PageInscriptionsDto(
    IReadOnlyList<LigneInscriptionDto> Lignes,
    int Page,
    int Taille,
    int TotalFiltre,
    int NombreDePages,
    IndicateursInscriptionsDto Indicateurs);

/// <summary>
/// Le registre des inscriptions d'un site : les cours en cours d'abord (celui qui finit le plus tôt en tête),
/// puis les suspendus, les terminés et les annulés ; indicateurs, vues, recherche, filtres langue et niveau, pages.
/// </summary>
/// <remarks>Calcul en mémoire, comme la liste des apprenants : un site compte quelques centaines d'inscriptions.</remarks>
public sealed class ListerInscriptions(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    /// <summary>Un niveau qui finit dans ce délai est signalé : le moment de préparer la suite.</summary>
    public const int JoursAvantFinDeNiveau = 14;

    public async Task<PageInscriptionsDto> ExecuterAsync(ListerInscriptionsRequete requete, CancellationToken ct = default)
    {
        DateOnly aujourdHui = horloge.AujourdHui();
        Guid? siteId = perimetre.SiteImpose ?? requete.SiteId;

        IReadOnlyList<Inscription> duSite = await inscriptions.ListerParSiteAsync(siteId, ct);
        Dictionary<Guid, Apprenant> parId = (await apprenants.ListerParIdsAsync(
                duSite.Select(i => i.ApprenantId).Distinct().ToList(), ct))
            .ToDictionary(a => a.Id);

        ILookup<Guid, Inscription> parApprenant = duSite.ToLookup(i => i.ApprenantId);
        List<LigneInscriptionDto> lignes = duSite
            .Where(i => parId.ContainsKey(i.ApprenantId))
            .Select(i => VersLigne(i, parId[i.ApprenantId], parApprenant[i.ApprenantId], aujourdHui))
            .OrderBy(l => OrdreDuStatut(l.Statut))
            .ThenBy(l => l.Statut == StatutInscription.Terminee ? DateOnly.MaxValue.DayNumber - (l.DateFin ?? l.DateFinNiveau).DayNumber : l.DateFinNiveau.DayNumber)
            .ThenBy(l => l.Nom, Recherche.OrdreAlphabetique)
            .ThenBy(l => l.Prenom, Recherche.OrdreAlphabetique)
            .ToList();

        IndicateursInscriptionsDto indicateurs = new(
            lignes.Count(l => Dans(l, VueInscriptions.EnCours, aujourdHui)),
            lignes.Count(l => Dans(l, VueInscriptions.Suspendues, aujourdHui)),
            lignes.Count(l => Dans(l, VueInscriptions.FinissentBientot, aujourdHui)),
            lignes.Count(l => Dans(l, VueInscriptions.PretesPourNiveauSuivant, aujourdHui)),
            lignes.Count(l => Dans(l, VueInscriptions.EnRetard, aujourdHui)));

        List<LigneInscriptionDto> filtrees = lignes
            .Where(l => requete.Vue is null || Dans(l, requete.Vue.Value, aujourdHui))
            .Where(l => requete.LangueId is null || l.LangueId == requete.LangueId)
            .Where(l => requete.Niveau is null || l.Niveau == requete.Niveau)
            .Where(l => Recherche.Correspond(l.Nom, l.Prenom, l.Telephone, requete.Texte))
            .ToList();

        int taille = Pagination.Taille(requete.Taille);
        int nombreDePages = (int)Math.Ceiling(filtrees.Count / (double)taille);
        int page = Math.Clamp(requete.Page, 1, Math.Max(1, nombreDePages));

        return new PageInscriptionsDto(
            filtrees.Skip((page - 1) * taille).Take(taille).ToList(),
            page,
            taille,
            filtrees.Count,
            nombreDePages,
            indicateurs);
    }

    private static bool Dans(LigneInscriptionDto ligne, VueInscriptions vue, DateOnly aujourdHui) => vue switch
    {
        VueInscriptions.EnCours => ligne.Statut == StatutInscription.Active && !ligne.NiveauFini,
        VueInscriptions.NiveauFini => ligne.NiveauFini,
        VueInscriptions.Suspendues => ligne.Statut == StatutInscription.Suspendue,
        VueInscriptions.FinissentBientot => ligne.Statut == StatutInscription.Active
            && ligne.DateFinNiveau >= aujourdHui
            && ligne.DateFinNiveau <= aujourdHui.AddDays(JoursAvantFinDeNiveau)
            && !ligne.PretePourNiveauSuivant,
        // Un dossier terminé peut encore continuer, mais il ne réclame plus rien : il ne gonfle pas cette liste.
        VueInscriptions.PretesPourNiveauSuivant => ligne.PretePourNiveauSuivant && ligne.Statut == StatutInscription.Active,
        VueInscriptions.EnRetard => ligne.EnRetard,
        VueInscriptions.Terminees => ligne.Statut == StatutInscription.Terminee,
        VueInscriptions.Annulees => ligne.Statut == StatutInscription.Annulee,
        _ => true,
    };

    private static int OrdreDuStatut(StatutInscription statut) => statut switch
    {
        StatutInscription.Active => 0,
        StatutInscription.Suspendue => 1,
        StatutInscription.Terminee => 2,
        _ => 3,
    };

    private static LigneInscriptionDto VersLigne(Inscription i, Apprenant a, IEnumerable<Inscription> deLApprenant, DateOnly aujourdHui) => new(
        i.Id,
        a.Id,
        a.Nom,
        a.Prenom,
        a.Telephone.Valeur,
        i.LangueId,
        i.Niveau,
        i.Statut,
        i.DateDebut,
        i.DateFinNiveau,
        i.DateFin,
        i.TotalDu.Valeur,
        i.TotalRegle.Valeur,
        i.ResteAPayer.Valeur,
        i.Impayes(aujourdHui).Count > 0,
        i.Examen is null ? i.Niveau.Suivant() : null,
        i.EstPretePourLeNiveauSuivant(aujourdHui) && !PasserAuNiveauSuivant.DejaSuivi(i, deLApprenant),
        a.PhotoModifieeLe,
        i.Examen,
        i.NiveauFini(aujourdHui),
        i.AvanceRecue.Valeur);
}
