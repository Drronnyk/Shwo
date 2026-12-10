using Shwo.Domain.Common;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Racine de l'agrégat Inscription : un apprenant suit une langue à un niveau, dans un site,
/// à partir d'une date. Elle contrôle ses échéances (frais et mensualités) et ses paiements.
/// </summary>
/// <remarks>
/// Cycle de vie : Active ⇄ Suspendue, puis Terminee (état final).
/// Règles des mensualités (cahier de cadrage) :
/// échéance au jour anniversaire, mois entier sans prorata, impayé 7 jours après l'échéance.
/// </remarks>
public sealed class Inscription : Entite
{
    /// <summary>Nombre de jours après l'échéance avant qu'une somme non réglée soit un impayé.</summary>
    public const int DelaiDeGraceEnJours = 7;

    private readonly List<Echeance> _echeances = [];
    private readonly List<Paiement> _paiements = [];

    public Guid ApprenantId { get; private set; }

    public Guid SiteId { get; private set; }

    public Guid LangueId { get; private set; }

    public Niveau Niveau { get; private set; }

    public DateOnly DateDebut { get; private set; }

    public DateOnly? DateFin { get; private set; }

    public StatutInscription Statut { get; private set; }

    /// <summary>Mensualité copiée depuis le tarif au moment de l'inscription.</summary>
    public Montant Mensualite { get; private set; }

    /// <summary>Frais d'inscription copiés depuis les paramètres du centre au moment de l'inscription.</summary>
    public Montant FraisInscription { get; private set; }

    /// <summary>
    /// Combien de mensualités compte l'inscription, copié depuis la langue au moment de l'inscription.
    /// Null pour les inscriptions faites avant ce réglage : leurs mensualités continuent jusqu'à la fin des cours.
    /// </summary>
    public int? NombreEcheances { get; private set; }

    /// <summary>
    /// Date à partir de laquelle on compte les jours anniversaires : la date de début,
    /// ou la date de reprise après une suspension.
    /// </summary>
    public DateOnly DateAncrage { get; private set; }

    /// <summary>Nombre de mensualités déjà générées depuis la date d'ancrage.</summary>
    public int MoisFacturesDepuisAncrage { get; private set; }

    public IReadOnlyList<Echeance> Echeances => _echeances.AsReadOnly();

    public IReadOnlyList<Paiement> Paiements => _paiements.AsReadOnly();

    public DateOnly ProchaineDateEcheance => DateAncrage.AddMonths(MoisFacturesDepuisAncrage);

    /// <summary>Vrai quand toutes les mensualités prévues sont générées : il n'y a plus de prochaine échéance.</summary>
    public bool MensualitesToutesGenerees =>
        NombreEcheances is { } prevues && _echeances.Count(e => e.Type == TypeEcheance.Mensualite) >= prevues;

    /// <summary>
    /// Constructeur réservé à EF Core, qui reconstruit l'objet depuis la base
    /// puis remplit ses propriétés. Il est privé : le code métier passe toujours par Creer().
    /// </summary>
    private Inscription()
    {
        Mensualite = null!;
        FraisInscription = null!;
    }

    private Inscription(Guid apprenantId, Guid siteId, Tarif tarif, Montant fraisInscription, DateOnly dateDebut, int? nombreEcheances)
    {
        ApprenantId = apprenantId;
        SiteId = siteId;
        LangueId = tarif.LangueId;
        Niveau = tarif.Niveau;
        Mensualite = tarif.Mensualite;
        FraisInscription = fraisInscription;
        NombreEcheances = nombreEcheances;
        DateDebut = dateDebut;
        DateAncrage = dateDebut;
        Statut = StatutInscription.Active;
    }

    /// <summary>
    /// Crée l'inscription avec ses frais d'inscription (s'ils ne sont pas nuls)
    /// et sa première mensualité, toutes deux dues le jour du début.
    /// </summary>
    /// <param name="nombreEcheances">Le nombre de mensualités du niveau ; null : jusqu'à la fin des cours.</param>
    public static Inscription Creer(
        Guid apprenantId,
        Guid siteId,
        Tarif tarif,
        Montant fraisInscription,
        DateOnly dateDebut,
        int? nombreEcheances = null)
    {
        Garde.IdObligatoire(apprenantId, "L'apprenant de l'inscription", nameof(apprenantId));
        Garde.IdObligatoire(siteId, "Le site de l'inscription", nameof(siteId));
        ArgumentNullException.ThrowIfNull(tarif);
        ArgumentNullException.ThrowIfNull(fraisInscription);

        if (nombreEcheances is < 1)
        {
            throw new ArgumentException("Une inscription compte au moins une mensualité.", nameof(nombreEcheances));
        }

        if (dateDebut == default)
        {
            throw new ArgumentException("La date de début de l'inscription est obligatoire.", nameof(dateDebut));
        }

        Inscription inscription = new(apprenantId, siteId, tarif, fraisInscription, dateDebut, nombreEcheances);

        if (inscription.FraisInscription != Montant.Zero)
        {
            inscription._echeances.Add(Echeance.FraisInscription(dateDebut, inscription.FraisInscription));
        }

        inscription.GenererEcheancesJusquAu(dateDebut);

        return inscription;
    }

    /// <summary>
    /// Ajoute toutes les mensualités dont le jour anniversaire est arrivé.
    /// Appelée chaque jour par la tâche planifiée. Sans effet si l'inscription n'est pas active,
    /// ni une fois toutes les mensualités prévues générées.
    /// </summary>
    public void GenererEcheancesJusquAu(DateOnly aujourdHui)
    {
        if (Statut != StatutInscription.Active)
        {
            return;
        }

        while (ProchaineDateEcheance <= aujourdHui && !MensualitesToutesGenerees)
        {
            int numero = _echeances.Count(e => e.Type == TypeEcheance.Mensualite) + 1;
            _echeances.Add(Echeance.Mensualite(numero, ProchaineDateEcheance, Mensualite));
            MoisFacturesDepuisAncrage++;
        }
    }

    public void Suspendre()
    {
        if (Statut != StatutInscription.Active)
        {
            throw new InvalidOperationException("Seule une inscription active peut être suspendue.");
        }

        Statut = StatutInscription.Suspendue;
    }

    /// <summary>
    /// Reprend les cours. Si le dernier mois facturé n'est pas encore écoulé, le jour anniversaire
    /// ne change pas : on ne refacture jamais un mois déjà dû. Sinon, la date de reprise devient
    /// le nouveau jour anniversaire et une mensualité est due ce jour-là.
    /// Les mois passés en suspension ne sont pas facturés.
    /// </summary>
    public void Reprendre(DateOnly dateReprise)
    {
        if (Statut != StatutInscription.Suspendue)
        {
            throw new InvalidOperationException("Seule une inscription suspendue peut reprendre.");
        }

        if (dateReprise < DateDebut)
        {
            throw new ArgumentException("La date de reprise ne peut pas précéder la date de début.", nameof(dateReprise));
        }

        if (dateReprise >= ProchaineDateEcheance)
        {
            DateAncrage = dateReprise;
            MoisFacturesDepuisAncrage = 0;
        }

        Statut = StatutInscription.Active;
        GenererEcheancesJusquAu(dateReprise);
    }

    /// <summary>
    /// Termine l'inscription. Aucune nouvelle mensualité n'est générée.
    /// La date de fin dit quand les cours se sont arrêtés : les mensualités datées après elle
    /// et sur lesquelles rien n'a été payé sont retirées (l'apprenant a arrêté sans prévenir,
    /// la fin est saisie plus tard). Les frais d'inscription et tout ce qui a été payé restent.
    /// </summary>
    public void Terminer(DateOnly dateFin)
    {
        if (Statut == StatutInscription.Terminee)
        {
            throw new InvalidOperationException("L'inscription est déjà terminée.");
        }

        if (dateFin < DateDebut)
        {
            throw new ArgumentException("La date de fin ne peut pas précéder la date de début.", nameof(dateFin));
        }

        HashSet<Echeance> nonDues = Situation()
            .Where(s => s.Echeance.Type == TypeEcheance.Mensualite
                && s.Echeance.DateEcheance > dateFin
                && s.MontantPaye == Montant.Zero)
            .Select(s => s.Echeance)
            .ToHashSet();
        _echeances.RemoveAll(nonDues.Contains);

        DateFin = dateFin;
        Statut = StatutInscription.Terminee;
    }

    /// <summary>
    /// Enregistre une somme reçue. Un paiement partiel est accepté, et un trop-perçu
    /// devient une avance sur les prochaines mensualités.
    /// </summary>
    public Paiement EnregistrerPaiement(Montant montant, ModePaiement mode, string? reference, DateOnly datePaiement)
    {
        Paiement paiement = Paiement.Creer(montant, mode, reference, datePaiement);
        _paiements.Add(paiement);
        return paiement;
    }

    public void AnnulerPaiement(Guid paiementId, string motif)
    {
        Paiement paiement = _paiements.SingleOrDefault(p => p.Id == paiementId)
            ?? throw new InvalidOperationException("Ce paiement n'appartient pas à cette inscription.");

        paiement.Annuler(motif);
    }

    public Montant TotalDu => _echeances.Aggregate(Montant.Zero, (total, e) => total + e.MontantDu);

    public Montant TotalPaye => _paiements
        .Where(p => !p.EstAnnule)
        .Aggregate(Montant.Zero, (total, p) => total + p.Montant);

    public Montant ResteAPayer => TotalPaye >= TotalDu ? Montant.Zero : TotalDu - TotalPaye;

    public Montant Avance => TotalPaye > TotalDu ? TotalPaye - TotalDu : Montant.Zero;

    /// <summary>
    /// Répartit les paiements valides sur les échéances, de la plus ancienne à la plus récente.
    /// Le calcul est refait à chaque fois : une annulation se reflète donc immédiatement.
    /// </summary>
    public IReadOnlyList<SituationEcheance> Situation()
    {
        Montant disponible = TotalPaye;
        List<SituationEcheance> situation = [];

        foreach (Echeance echeance in _echeances.OrderBy(e => e.DateEcheance).ThenBy(e => e.Numero))
        {
            Montant paye = disponible >= echeance.MontantDu ? echeance.MontantDu : disponible;
            disponible -= paye;
            situation.Add(new SituationEcheance(echeance, paye, echeance.MontantDu - paye));
        }

        return situation;
    }

    /// <summary>
    /// Les échéances non soldées dont le délai de grâce de 7 jours est dépassé.
    /// Exemple : échéance le 20 avril, impayée à partir du 28 avril.
    /// </summary>
    public IReadOnlyList<SituationEcheance> Impayes(DateOnly aujourdHui) =>
        Situation()
            .Where(s => !s.EstSoldee && aujourdHui > s.Echeance.DateEcheance.AddDays(DelaiDeGraceEnJours))
            .ToList();
}
