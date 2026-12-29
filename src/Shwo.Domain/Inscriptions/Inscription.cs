using Shwo.Domain.Common;
using Shwo.Domain.Examens;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Inscriptions;

/// <summary>
/// Racine de l'agrégat Inscription : un apprenant suit une session, donc une langue à un niveau (ou la préparation
/// d'un examen), dans un site, à partir d'une date. Elle contrôle ses échéances et ses paiements.
/// </summary>
/// <remarks>
/// Cycle de vie : Active ⇄ Suspendue, puis Terminee. Annulee (état final) pour une inscription faite par erreur.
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
    private readonly List<LivreCompris> _livresCompris = [];

    public Guid ApprenantId { get; private set; }

    public Guid SiteId { get; private set; }

    public Guid LangueId { get; private set; }

    public Niveau Niveau { get; private set; }

    /// <summary>La session suivie. Null pour les inscriptions faites avant l'arrivée des sessions.</summary>
    public Guid? SessionId { get; private set; }

    /// <summary>
    /// Le nom de l'examen préparé, copié au moment de l'inscription (« Goethe-Zertifikat B1 »). Null pour un cours :
    /// c'est ce qui distingue une préparation.
    /// </summary>
    public string? Examen { get; private set; }

    public DateOnly DateDebut { get; private set; }

    /// <summary>Quand le niveau se termine : la date de début plus sa durée. Le prix du niveau est dû ce jour-là.</summary>
    public DateOnly DateFinNiveau { get; private set; }

    /// <summary>Quand les cours se sont réellement arrêtés, une fois l'inscription terminée.</summary>
    public DateOnly? DateFin { get; private set; }

    /// <summary>La dernière relance envoyée à l'apprenant pour ce dossier. Null : jamais relancé.</summary>
    public DateTimeOffset? RelanceLe { get; private set; }

    public StatutInscription Statut { get; private set; }

    /// <summary>Pourquoi l'inscription a été annulée. Null tant qu'elle ne l'est pas.</summary>
    public string? MotifAnnulation { get; private set; }

    public DateOnly? AnnuleeLe { get; private set; }

    /// <summary>En cours ou en pause : elle garde sa place dans la session. Terminée ou annulée, elle la libère.</summary>
    public bool EstOuverte => Statut is StatutInscription.Active or StatutInscription.Suspendue;

    /// <summary>Le prix du niveau, copié depuis le tarif au moment de l'inscription.</summary>
    public Montant Prix { get; private set; }

    /// <summary>Les frais d'inscription, copiés depuis la langue au moment de l'inscription.</summary>
    public Montant FraisInscription { get; private set; }

    /// <summary>Le dossier du niveau d'avant, quand on y est arrivé par « Débuter le niveau suivant ».</summary>
    public Guid? PrecedenteId { get; private set; }

    /// <summary>
    /// L'avance venue du niveau d'avant. Elle règle ce cours, mais ce n'est pas un encaissement :
    /// la caisse l'a déjà comptée le jour où l'argent a été reçu.
    /// </summary>
    public Montant AvanceRecue { get; private set; }

    /// <summary>L'avance partie vers le niveau suivant : elle n'est plus disponible ici.</summary>
    public Montant AvanceReportee { get; private set; }

    public IReadOnlyList<Echeance> Echeances => _echeances.AsReadOnly();

    public IReadOnlyList<Paiement> Paiements => _paiements.AsReadOnly();

    /// <summary>Les documents vendus à l'apprenant, payés comptant : ils ne comptent pas dans ce qu'il doit.</summary>
    public IReadOnlyList<VenteDocument> Ventes => _ventes.AsReadOnly();

    /// <summary>Les livres compris dans les frais, remis ou encore à remettre. Ils ne changent rien à ce qui est dû.</summary>
    public IReadOnlyList<LivreCompris> LivresCompris => _livresCompris.AsReadOnly();

    /// <summary>
    /// Constructeur réservé à EF Core, qui reconstruit l'objet depuis la base
    /// puis remplit ses propriétés. Il est privé : le code métier passe toujours par Creer().
    /// </summary>
    private Inscription()
    {
        Prix = null!;
        FraisInscription = null!;
        AvanceRecue = null!;
        AvanceReportee = null!;
    }

    private Inscription(
        Guid apprenantId, Guid siteId, Guid langueId, Niveau niveau, Montant prix, Montant fraisInscription, DateOnly dateDebut, DateOnly dateFinNiveau)
    {
        ApprenantId = apprenantId;
        SiteId = siteId;
        LangueId = langueId;
        Niveau = niveau;
        Prix = prix;
        FraisInscription = fraisInscription;
        DateDebut = dateDebut;
        DateFinNiveau = dateFinNiveau;
        AvanceRecue = Montant.Zero;
        AvanceReportee = Montant.Zero;
        Statut = StatutInscription.Active;
    }

    /// <summary>
    /// Crée une inscription sans session, comme avant leur arrivée : les frais d'inscription (s'ils ne sont pas nuls)
    /// sont dus le jour du début, le prix du niveau à la fin du niveau.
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
        Inscription inscription = new(
            apprenantId, siteId, tarif.LangueId, tarif.Niveau, tarif.Prix, fraisInscription, dateDebut, dateFinNiveau);
        inscription.CreerEcheances();
        return inscription;
    }

    /// <summary>Les frais (s'ils ne sont pas nuls) sont dus le premier jour, le prix à la fin.</summary>
    private void CreerEcheances()
    {
        if (FraisInscription != Montant.Zero)
        {
            _echeances.Add(Echeance.FraisInscription(DateDebut, FraisInscription));
        }

        _echeances.Add(Echeance.PrixNiveau(DateFinNiveau, Prix));
    }

    /// <summary>
    /// Inscrit à un cours : le prix du niveau et les frais de la langue, aux dates de la session.
    /// </summary>
    /// <param name="arrivee">
    /// Le jour de l'inscription. Avant le début, les cours commencent avec la session ; après (un retardataire),
    /// ce jour-là, et les frais sont dus à ce moment. Dans tous les cas, on finit avec les autres et on paie le prix entier.
    /// </param>
    public static Inscription CreerPourCours(
        Guid apprenantId, Session session, Tarif tarif, Montant fraisInscription, DateOnly arrivee)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(tarif);
        ArgumentNullException.ThrowIfNull(fraisInscription);
        if (session.Type != TypeSession.Cours
            || (tarif.LangueId, tarif.SiteId, tarif.Niveau) != (session.LangueId, session.SiteId, session.Niveau))
        {
            throw new ArgumentException("Ce tarif n'est pas celui de la session.", nameof(tarif));
        }

        return DansLaSession(apprenantId, session, tarif.Prix, fraisInscription, null, arrivee);
    }

    /// <summary>Inscrit à la préparation d'un examen : le prix fixé sur la session, sans frais d'inscription.</summary>
    public static Inscription CreerPourPreparation(Guid apprenantId, Session session, Examen examen, DateOnly arrivee)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(examen);
        if (session.ExamenId != examen.Id)
        {
            throw new ArgumentException("Cet examen n'est pas celui de la session.", nameof(examen));
        }

        Montant prix = session.Prix ?? throw new InvalidOperationException("Cette préparation n'a pas encore de prix.");
        return DansLaSession(apprenantId, session, prix, Montant.Zero, examen.Nom, arrivee);
    }

    private static Inscription DansLaSession(
        Guid apprenantId, Session session, Montant prix, Montant frais, string? examen, DateOnly arrivee)
    {
        Garde.IdObligatoire(apprenantId, "L'apprenant de l'inscription", nameof(apprenantId));
        DateOnly debut = arrivee > session.DateDebut ? arrivee : session.DateDebut;
        if (debut >= session.DateFin)
        {
            throw new InvalidOperationException("Cette session est terminée.");
        }

        Inscription inscription = new(
            apprenantId, session.SiteId, session.LangueId, session.Niveau, prix, frais, debut, session.DateFin)
        {
            SessionId = session.Id,
            Examen = examen,
        };
        inscription.CreerEcheances();
        return inscription;
    }

    /// <summary>
    /// La session a changé de dates : le cours et ce qui est dû suivent. Celui qui devait commencer avec la session
    /// commence toujours avec elle ; un retardataire garde son jour d'arrivée. Un dossier terminé ou annulé ne bouge plus.
    /// </summary>
    /// <param name="ancienDebut">Le début de la session avant le changement.</param>
    public void SuivreSession(Session session, DateOnly ancienDebut)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (SessionId != session.Id)
        {
            throw new InvalidOperationException("Cette inscription n'est pas dans cette session.");
        }

        if (!EstOuverte)
        {
            return;
        }

        DateOnly debut = DateDebut == ancienDebut || DateDebut < session.DateDebut ? session.DateDebut : DateDebut;
        if (debut >= session.DateFin)
        {
            throw new InvalidOperationException(
                $"Un inscrit est arrivé le {debut:dd/MM/yyyy} : la session ne peut pas finir avant.");
        }

        DateDebut = debut;
        DateFinNiveau = session.DateFin;
        foreach (Echeance echeance in _echeances)
        {
            echeance.Deplacer(echeance.Type == TypeEcheance.PrixNiveau ? DateFinNiveau : DateDebut);
        }
    }

    /// <summary>
    /// Passe du matin au soir : une session du même cours, dans le même site et aux mêmes dates.
    /// Rien d'autre ne change : ni les dates, ni ce qui est dû, ni les paiements.
    /// </summary>
    public void ChangerDeCreneau(Session actuelle, Session nouvelle)
    {
        ArgumentNullException.ThrowIfNull(actuelle);
        ArgumentNullException.ThrowIfNull(nouvelle);
        if (!EstOuverte)
        {
            throw new InvalidOperationException($"Cette inscription est {LibelleClose} : elle ne change plus de créneau.");
        }

        if (SessionId != actuelle.Id || !actuelle.EstLaMemeAUnAutreCreneau(nouvelle))
        {
            throw new InvalidOperationException("On ne change de créneau qu'entre deux sessions du même cours, dans le même site et aux mêmes dates.");
        }

        SessionId = nouvelle.Id;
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
        if (!EstOuverte)
        {
            throw new InvalidOperationException($"L'inscription est déjà {LibelleClose}.");
        }

        if (dateFin < DateDebut)
        {
            throw new ArgumentException("La date de fin ne peut pas précéder la date de début.", nameof(dateFin));
        }

        DateFin = dateFin;
        Statut = StatutInscription.Terminee;
    }

    /// <summary>
    /// Annule une inscription faite par erreur, quel que soit son avancement : plus rien n'est dû. L'argent reçu et le
    /// livre remis se règlent d'abord, pour que la caisse et le stock restent justes. Les documents achetés à part ne bougent pas.
    /// </summary>
    public void Annuler(string motif, DateOnly le)
    {
        if (Statut == StatutInscription.Annulee)
        {
            throw new InvalidOperationException("L'inscription est déjà annulée.");
        }

        if (TotalPaye != Montant.Zero)
        {
            throw new InvalidOperationException("Annulez d'abord les paiements de cette inscription.");
        }

        if (AvanceReportee != Montant.Zero)
        {
            throw new InvalidOperationException(AvanceDejaReportee);
        }

        if (_livresCompris.FirstOrDefault(l => l.RemisLe is not null) is LivreCompris remis)
        {
            throw new InvalidOperationException($"« {remis.Titre} » a déjà été remis : annulez d'abord sa remise.");
        }

        MotifAnnulation = Garde.TexteObligatoire(motif, "Le motif d'annulation", Paiement.LongueurMaxMotif, nameof(motif));
        AnnuleeLe = le;
        Statut = StatutInscription.Annulee;
    }

    private string LibelleClose => Statut == StatutInscription.Annulee ? "annulée" : "terminée";

    private void RefuserSiAnnulee()
    {
        if (Statut == StatutInscription.Annulee)
        {
            throw new InvalidOperationException("Cette inscription est annulée.");
        }
    }

    /// <summary>
    /// Enregistre une somme reçue, même après la fin des cours : ce qui est dû reste dû.
    /// Un paiement partiel est accepté, et un trop-perçu devient une avance.
    /// </summary>
    public Paiement EnregistrerPaiement(Montant montant, ModePaiement mode, string? reference, DateOnly datePaiement)
    {
        RefuserSiAnnulee();
        Paiement paiement = Paiement.Creer(montant, mode, reference, datePaiement);
        _paiements.Add(paiement);
        return paiement;
    }

    public void AnnulerPaiement(Guid paiementId, string motif)
    {
        Paiement paiement = _paiements.SingleOrDefault(p => p.Id == paiementId)
            ?? throw new InvalidOperationException("Ce paiement n'appartient pas à cette inscription.");

        // L'argent sert déjà au niveau suivant : on ne peut pas l'annuler ici tant qu'il y est.
        if (!paiement.EstAnnule && TotalPaye - paiement.Montant + AvanceRecue < AvanceReportee)
        {
            throw new InvalidOperationException(AvanceDejaReportee);
        }

        paiement.Annuler(motif);
    }

    private const string AvanceDejaReportee =
        "L'avance de cette inscription a été reportée sur le niveau suivant : annulez d'abord l'inscription à ce niveau.";

    /// <summary>
    /// Continue ce dossier dans celui du niveau suivant : l'ancien se termine à la fin de son niveau s'il ne l'était pas,
    /// et son avance éventuelle passe en entier sur le nouveau.
    /// </summary>
    public void ContinuerDans(Inscription suivante)
    {
        ArgumentNullException.ThrowIfNull(suivante);
        if ((suivante.ApprenantId, suivante.LangueId) != (ApprenantId, LangueId) || suivante.Niveau != Niveau.Suivant())
        {
            throw new ArgumentException("Ce n'est pas le niveau suivant de cette inscription.", nameof(suivante));
        }

        if (EstOuverte)
        {
            Terminer(DateFinNiveau);
        }

        Montant avance = Avance;
        suivante.PrecedenteId = Id;
        suivante.AvanceRecue = avance;
        AvanceReportee += avance;
    }

    /// <summary>L'inscription suivante est annulée : son avance revient sur ce dossier.</summary>
    public void ReprendreAvance(Inscription suivante)
    {
        ArgumentNullException.ThrowIfNull(suivante);
        if (suivante.PrecedenteId != Id || suivante.Statut != StatutInscription.Annulee)
        {
            throw new InvalidOperationException("L'avance ne revient que d'un niveau suivant annulé.");
        }

        AvanceReportee -= suivante.AvanceRecue;
        suivante.AvanceRecue = Montant.Zero;
    }

    /// <summary>
    /// Vend un document à l'apprenant, payé comptant. Le titre et le prix sont copiés du catalogue.
    /// Le stock du site, lui, est tenu par le document : le cas d'usage sort les exemplaires en même temps.
    /// </summary>
    /// <param name="paiementId">Le paiement de cours fait juste avant, s'il y en a un : réglés ensemble, ils partagent une facture.</param>
    public VenteDocument VendreDocument(
        Guid documentId, string titre, Montant prixUnitaire, int quantite, ModePaiement mode, string? reference, DateOnly dateVente,
        Guid? paiementId = null)
    {
        if (!EstOuverte)
        {
            throw new InvalidOperationException($"Cette inscription est {LibelleClose} : on n'y vend plus de documents.");
        }

        VenteDocument vente = VenteDocument.Creer(documentId, titre, prixUnitaire, quantite, mode, reference, dateVente);
        if (paiementId is not null)
        {
            Paiement paiement = _paiements.SingleOrDefault(p => p.Id == paiementId)
                ?? throw new InvalidOperationException("Ce paiement n'appartient pas à cette inscription.");
            vente.RattacherSiReglesEnsemble(paiement);
        }

        _ventes.Add(vente);
        return vente;
    }

    /// <summary>Les ventes à porter sur la facture de ce paiement. Une opération annulée n'est plus réunie à une autre.</summary>
    public IReadOnlyList<VenteDocument> VentesRegleesAvec(Paiement paiement)
    {
        ArgumentNullException.ThrowIfNull(paiement);
        return paiement.EstAnnule ? [] : [.. _ventes.Where(v => v.PaiementId == paiement.Id && !v.EstAnnulee).OrderBy(v => v.NumeroRecu)];
    }

    /// <summary>Annule une vente : elle reste dans l'historique avec son motif. Les exemplaires reviennent en stock (cas d'usage).</summary>
    public VenteDocument AnnulerVente(Guid venteId, string motif)
    {
        VenteDocument vente = _ventes.SingleOrDefault(v => v.Id == venteId)
            ?? throw new InvalidOperationException("Cette vente n'appartient pas à cette inscription.");

        vente.Annuler(motif);
        return vente;
    }

    /// <summary>
    /// Les livres compris à rappeler sur la facture de ce paiement : seulement la première encore valable,
    /// pour ne pas laisser croire à un nouveau livre à chaque versement.
    /// </summary>
    public IReadOnlyList<LivreCompris> LivresComprisSur(Paiement paiement) =>
        _paiements.Where(p => !p.EstAnnule).MinBy(p => p.NumeroRecu) == paiement ? LivresCompris : [];

    /// <summary>Donne droit à un livre sans supplément, une seule fois par livre. Il reste à remettre.</summary>
    public LivreCompris ComprendreLivre(Guid documentId, string titre)
    {
        if (_livresCompris.Any(l => l.DocumentId == documentId))
        {
            throw new InvalidOperationException($"« {titre} » est déjà compris dans cette inscription.");
        }

        LivreCompris livre = LivreCompris.Creer(documentId, titre);
        _livresCompris.Add(livre);
        return livre;
    }

    /// <summary>L'apprenant reçoit le livre. Refusé s'il l'a déjà : un livre perdu se rachète comme une vente ordinaire.</summary>
    public LivreCompris RemettreLivre(Guid livreId, DateOnly le)
    {
        RefuserSiAnnulee();
        LivreCompris livre = Livre(livreId);
        livre.Remettre(le);
        return livre;
    }

    /// <summary>Remise faite par erreur, ou livre rendu : il redevient à remettre.</summary>
    public LivreCompris AnnulerRemiseLivre(Guid livreId)
    {
        LivreCompris livre = Livre(livreId);
        livre.AnnulerRemise();
        return livre;
    }

    private LivreCompris Livre(Guid livreId) =>
        _livresCompris.SingleOrDefault(l => l.Id == livreId)
        ?? throw new InvalidOperationException("Ce livre n'est pas compris dans cette inscription.");

    /// <summary>Les échéances restent en base pour mémoire, mais une inscription annulée ne doit plus rien.</summary>
    private IEnumerable<Echeance> EcheancesDues => Statut == StatutInscription.Annulee ? [] : _echeances;

    public Montant TotalDu => EcheancesDues.Aggregate(Montant.Zero, (total, e) => total + e.MontantDu);

    /// <summary>L'argent encaissé sur ce dossier : ce que la caisse a reçu.</summary>
    public Montant TotalPaye => _paiements
        .Where(p => !p.EstAnnule)
        .Aggregate(Montant.Zero, (total, p) => total + p.Montant);

    /// <summary>Ce qui règle ce cours : l'argent encaissé, plus l'avance reçue, moins l'avance partie au niveau suivant.</summary>
    public Montant TotalRegle => TotalPaye + AvanceRecue - AvanceReportee;

    public Montant ResteAPayer => TotalRegle >= TotalDu ? Montant.Zero : TotalDu - TotalRegle;

    public Montant Avance => TotalRegle > TotalDu ? TotalRegle - TotalDu : Montant.Zero;

    /// <summary>Retient qu'une relance est partie. On ne relance que pour une somme en retard.</summary>
    public void NoterRelance(DateTimeOffset le, DateOnly aujourdHui)
    {
        if (Impayes(aujourdHui).Count == 0)
        {
            throw new InvalidOperationException("Ce dossier n'a rien en retard : il n'y a pas de relance à envoyer.");
        }

        RelanceLe = le;
    }

    /// <summary>
    /// Répartit les paiements valides sur les échéances, de la plus ancienne à la plus récente.
    /// Le calcul est refait à chaque fois : une annulation se reflète donc immédiatement.
    /// </summary>
    public IReadOnlyList<SituationEcheance> Situation()
    {
        Montant disponible = TotalRegle;
        List<SituationEcheance> situation = [];

        foreach (Echeance echeance in EcheancesDues.OrderBy(e => e.DateEcheance).ThenBy(e => e.Numero))
        {
            Montant paye = disponible >= echeance.MontantDu ? echeance.MontantDu : disponible;
            disponible -= paye;
            situation.Add(new SituationEcheance(echeance, paye, echeance.MontantDu - paye));
        }

        return situation;
    }

    /// <summary>
    /// Les cours sont finis mais le dossier attend encore « Terminer » ou le niveau suivant : il n'est plus « en cours ».
    /// Le dernier jour compte encore comme un jour de cours.
    /// </summary>
    public bool NiveauFini(DateOnly aujourdHui) => Statut == StatutInscription.Active && aujourdHui > DateFinNiveau;

    /// <summary>Des cours suivis en ce moment (ou en pause, ou à venir) : ce que comptent les effectifs.</summary>
    public bool EstEnCours(DateOnly aujourdHui) => EstOuverte && !NiveauFini(aujourdHui);

    /// <summary>
    /// Le niveau est fini (sa date de fin est arrivée) et entièrement payé : on peut proposer le niveau suivant, même si
    /// le dossier est déjà terminé, à condition d'avoir suivi le niveau jusqu'au bout.
    /// Jamais pour une inscription suspendue ou annulée, ni après le C2, ni pour une préparation d'examen.
    /// </summary>
    public bool EstPretePourLeNiveauSuivant(DateOnly aujourdHui) =>
        (Statut == StatutInscription.Active || (Statut == StatutInscription.Terminee && DateFin >= DateFinNiveau))
        && Examen is null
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
