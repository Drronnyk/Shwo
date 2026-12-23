using Shwo.Domain.Common;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Racine de l'agrégat Inscription : un apprenant suit une langue à un niveau, dans un site,
/// à partir d'une date. Elle contrôle ses échéances et ses paiements.
/// </summary>
/// <remarks>
/// Cycle de vie : Active ⇄ Suspendue, puis Terminee (état final).
/// Ce qui est dû : les frais d'inscription de la langue, le premier jour, puis le prix du niveau,
/// à la fin du niveau. Entre les deux, l'apprenant paie ce qu'il veut, quand il veut.
/// Les frais non réglés 7 jours après le début sont en retard ; le solde du niveau l'est dès le lendemain de la fin du niveau.
/// </remarks>
public sealed class Inscription : Entite
{
    /// <summary>Deux ans : au-delà, c'est sûrement une faute de frappe (même limite que les niveaux).</summary>
    public const int MaxSemaines = NiveauLangue.MaxSemaines;

    private readonly List<Echeance> _echeances = [];
    private readonly List<Paiement> _paiements = [];
    private readonly List<VenteDocument> _ventes = [];

    public Guid ApprenantId { get; private set; }

    public Guid SiteId { get; private set; }

    public Guid LangueId { get; private set; }

    public Niveau Niveau { get; private set; }

    public DateOnly DateDebut { get; private set; }

    /// <summary>Quand le niveau se termine : la date de début plus sa durée. Le prix du niveau est dû ce jour-là.</summary>
    public DateOnly DateFinNiveau { get; private set; }

    /// <summary>Quand les cours se sont réellement arrêtés, une fois l'inscription terminée.</summary>
    public DateOnly? DateFin { get; private set; }

    public StatutInscription Statut { get; private set; }

    /// <summary>Le prix du niveau, copié depuis le tarif au moment de l'inscription.</summary>
    public Montant Prix { get; private set; }

    /// <summary>Les frais d'inscription, copiés depuis la langue au moment de l'inscription.</summary>
    public Montant FraisInscription { get; private set; }

    public IReadOnlyList<Echeance> Echeances => _echeances.AsReadOnly();

    public IReadOnlyList<Paiement> Paiements => _paiements.AsReadOnly();

    /// <summary>Les documents vendus à l'apprenant, payés comptant : ils ne comptent pas dans ce qu'il doit.</summary>
    public IReadOnlyList<VenteDocument> Ventes => _ventes.AsReadOnly();

    /// <summary>
    /// Constructeur réservé à EF Core, qui reconstruit l'objet depuis la base
    /// puis remplit ses propriétés. Il est privé : le code métier passe toujours par Creer().
    /// </summary>
    private Inscription()
    {
        Prix = null!;
        FraisInscription = null!;
    }

    private Inscription(Guid apprenantId, Guid siteId, Tarif tarif, Montant fraisInscription, DateOnly dateDebut, DateOnly dateFinNiveau)
    {
        ApprenantId = apprenantId;
        SiteId = siteId;
        LangueId = tarif.LangueId;
        Niveau = tarif.Niveau;
        Prix = tarif.Prix;
        FraisInscription = fraisInscription;
        DateDebut = dateDebut;
        DateFinNiveau = dateFinNiveau;
        Statut = StatutInscription.Active;
    }

    /// <summary>
    /// Crée l'inscription : les frais d'inscription (s'ils ne sont pas nuls) sont dus le jour du début,
    /// le prix du niveau à la fin du niveau.
    /// </summary>
    /// <param name="dureeSemaines">La durée du niveau, copiée depuis la langue.</param>
    public static Inscription Creer(
        Guid apprenantId,
        Guid siteId,
        Tarif tarif,
        Montant fraisInscription,
        DateOnly dateDebut,
        int dureeSemaines)
    {
        Garde.IdObligatoire(apprenantId, "L'apprenant de l'inscription", nameof(apprenantId));
        Garde.IdObligatoire(siteId, "Le site de l'inscription", nameof(siteId));
        ArgumentNullException.ThrowIfNull(tarif);
        ArgumentNullException.ThrowIfNull(fraisInscription);

        if (dateDebut == default)
        {
            throw new ArgumentException("La date de début de l'inscription est obligatoire.", nameof(dateDebut));
        }

        if (dureeSemaines < 1 || dureeSemaines > MaxSemaines)
        {
            throw new ArgumentException(
                $"La durée du niveau doit être comprise entre 1 et {MaxSemaines} semaines.", nameof(dureeSemaines));
        }

        DateOnly dateFinNiveau = dateDebut.AddDays(7 * dureeSemaines);
        Inscription inscription = new(apprenantId, siteId, tarif, fraisInscription, dateDebut, dateFinNiveau);

        if (inscription.FraisInscription != Montant.Zero)
        {
            inscription._echeances.Add(Echeance.FraisInscription(dateDebut, inscription.FraisInscription));
        }

        inscription._echeances.Add(Echeance.PrixNiveau(dateFinNiveau, inscription.Prix));

        return inscription;
    }

    public void Suspendre()
    {
        if (Statut != StatutInscription.Active)
        {
            throw new InvalidOperationException("Seule une inscription active peut être suspendue.");
        }

        Statut = StatutInscription.Suspendue;
    }

    /// <summary>Reprend les cours. Ce qui est dû ne change pas.</summary>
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

        Statut = StatutInscription.Active;
    }

    /// <summary>
    /// Termine l'inscription à la date où les cours se sont arrêtés. Ce qui est dû reste dû :
    /// le prix du niveau ne se divise pas.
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

        DateFin = dateFin;
        Statut = StatutInscription.Terminee;
    }

    /// <summary>
    /// Enregistre une somme reçue. Un paiement partiel est accepté, et un trop-perçu devient une avance.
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

    /// <summary>
    /// Vend un document à l'apprenant, payé comptant. Le titre et le prix sont copiés du catalogue.
    /// Le stock du site, lui, est tenu par le document : le cas d'usage sort les exemplaires en même temps.
    /// </summary>
    public VenteDocument VendreDocument(
        Guid documentId, string titre, Montant prixUnitaire, int quantite, ModePaiement mode, string? reference, DateOnly dateVente)
    {
        if (Statut == StatutInscription.Terminee)
        {
            throw new InvalidOperationException("Cette inscription est terminée : on n'y vend plus de documents.");
        }

        VenteDocument vente = VenteDocument.Creer(documentId, titre, prixUnitaire, quantite, mode, reference, dateVente);
        _ventes.Add(vente);
        return vente;
    }

    /// <summary>Annule une vente : elle reste dans l'historique avec son motif. Les exemplaires reviennent en stock (cas d'usage).</summary>
    public VenteDocument AnnulerVente(Guid venteId, string motif)
    {
        VenteDocument vente = _ventes.SingleOrDefault(v => v.Id == venteId)
            ?? throw new InvalidOperationException("Cette vente n'appartient pas à cette inscription.");

        vente.Annuler(motif);
        return vente;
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
    /// Le niveau est fini (sa date de fin est arrivée) et entièrement payé : on peut proposer le niveau suivant.
    /// Jamais pour une inscription suspendue ou terminée, ni après le C2.
    /// </summary>
    public bool EstPretePourLeNiveauSuivant(DateOnly aujourdHui) =>
        Statut == StatutInscription.Active
        && Niveau.Suivant() is not null
        && ResteAPayer == Montant.Zero
        && aujourdHui >= DateFinNiveau;

    /// <summary>
    /// Les échéances non soldées dont la date limite est dépassée (voir Echeance.DateLimite).
    /// Exemple : niveau terminé le 12 juin, en retard à partir du 13 juin s'il n'est pas soldé.
    /// </summary>
    public IReadOnlyList<SituationEcheance> Impayes(DateOnly aujourdHui) =>
        Situation()
            .Where(s => !s.EstSoldee && aujourdHui > s.Echeance.DateLimite)
            .ToList();
}
