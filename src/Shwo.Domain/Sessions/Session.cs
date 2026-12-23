using Shwo.Domain.Common;
using Shwo.Domain.Examens;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Sessions;

/// <summary>
/// Un groupe qui commence et finit ensemble, dans un site : un cours de langue à un niveau, ou la préparation
/// d'un examen. Toute nouvelle inscription se fait dans une session, et c'est la session qui fixe les dates.
/// </summary>
/// <remarks>
/// Le site, la langue, le niveau et l'examen ne changent plus une fois la session créée : les inscriptions les ont copiés.
/// La session ne connaît pas ses inscrits (ce sont d'autres agrégats) : on lui donne leur nombre quand une règle en dépend.
/// </remarks>
public sealed class Session : Entite
{
    /// <summary>Au-delà, c'est sûrement une faute de frappe.</summary>
    public const int MaxPlaces = 500;

    private readonly List<DayOfWeek> _jours = [];

    public Guid SiteId { get; private set; }

    public TypeSession Type { get; private set; }

    public Guid LangueId { get; private set; }

    /// <summary>Le niveau du cours, ou celui que vise l'examen.</summary>
    public Niveau Niveau { get; private set; }

    /// <summary>L'examen préparé. Null pour un cours.</summary>
    public Guid? ExamenId { get; private set; }

    public DateOnly DateDebut { get; private set; }

    public DateOnly DateFin { get; private set; }

    /// <summary>Le nombre de places. Null : pas de limite.</summary>
    public int? Places { get; private set; }

    /// <summary>Pendant combien de jours après le début on peut encore s'inscrire. Zéro : le premier jour au plus tard.</summary>
    public int JoursRetardAdmis { get; private set; }

    /// <summary>
    /// Le prix d'une préparation, fixé par le directeur ; tant qu'il manque, personne ne peut s'y inscrire.
    /// Toujours null pour un cours, dont le prix vient des tarifs.
    /// </summary>
    public Montant? Prix { get; private set; }

    public Guid? EnseignantId { get; private set; }

    /// <summary>Vrai quand on a fermé les inscriptions à la main. Les inscrits continuent leur cours.</summary>
    public bool InscriptionsFermees { get; private set; }

    /// <summary>Le moment de la journée (« Matin, 8 h – 10 h 30 »). Null tant qu'il n'est pas choisi.</summary>
    public Guid? CreneauId { get; private set; }

    /// <summary>Les jours de cours, du lundi au dimanche. Vide tant qu'ils ne sont pas connus.</summary>
    public IReadOnlyList<DayOfWeek> Jours => _jours;

    /// <summary>Le dernier jour où un retardataire peut encore rejoindre la session.</summary>
    public DateOnly DernierJourInscription => DateDebut.AddDays(JoursRetardAdmis);

    /// <summary>Constructeur réservé à EF Core.</summary>
    private Session()
    {
    }

    private Session(Guid siteId, TypeSession type, Guid langueId, Niveau niveau, Guid? examenId, DateOnly dateDebut, DateOnly dateFin)
    {
        SiteId = siteId;
        Type = type;
        LangueId = langueId;
        Niveau = niveau;
        ExamenId = examenId;
        DateDebut = dateDebut;
        DateFin = dateFin;
    }

    public static Session CreerCours(Guid siteId, Guid langueId, Niveau niveau, DateOnly dateDebut, DateOnly dateFin)
    {
        Garde.IdObligatoire(siteId, "Le site de la session", nameof(siteId));
        Garde.IdObligatoire(langueId, "La langue de la session", nameof(langueId));
        if (!Enum.IsDefined(niveau))
        {
            throw new ArgumentException("Le niveau de la session est inconnu.", nameof(niveau));
        }

        VerifierDates(dateDebut, dateFin, joursRetardAdmis: 0);
        return new Session(siteId, TypeSession.Cours, langueId, niveau, null, dateDebut, dateFin);
    }

    /// <summary>La langue et le niveau sont ceux de l'examen.</summary>
    public static Session CreerPreparation(Guid siteId, Examen examen, DateOnly dateDebut, DateOnly dateFin)
    {
        Garde.IdObligatoire(siteId, "Le site de la session", nameof(siteId));
        ArgumentNullException.ThrowIfNull(examen);
        if (!examen.Actif)
        {
            throw new InvalidOperationException($"« {examen.Nom} » est retiré du catalogue : remettez-le avant de créer une préparation.");
        }

        VerifierDates(dateDebut, dateFin, joursRetardAdmis: 0);
        return new Session(siteId, TypeSession.Preparation, examen.LangueId, examen.Niveau, examen.Id, dateDebut, dateFin);
    }

    /// <summary>
    /// Change les dates et le délai des retardataires. Les inscriptions en cours doivent suivre
    /// (Inscription.SuivreSession) : c'est le cas d'usage qui s'en charge.
    /// </summary>
    public void Planifier(DateOnly dateDebut, DateOnly dateFin, int joursRetardAdmis)
    {
        VerifierDates(dateDebut, dateFin, joursRetardAdmis);
        DateDebut = dateDebut;
        DateFin = dateFin;
        JoursRetardAdmis = joursRetardAdmis;
    }

    /// <summary>Fixe le nombre de places (null : sans limite), jamais en dessous de celles déjà prises.</summary>
    public void DefinirPlaces(int? places, int placesPrises)
    {
        if (places is < 1 or > MaxPlaces)
        {
            throw new ArgumentException($"Le nombre de places doit être compris entre 1 et {MaxPlaces}.", nameof(places));
        }

        if (places < placesPrises)
        {
            throw new InvalidOperationException(
                $"{placesPrises} place{(placesPrises > 1 ? "s sont déjà prises" : " est déjà prise")} : la session ne peut pas en avoir moins.");
        }

        Places = places;
    }

    /// <summary>Le nouveau prix vaut pour les inscriptions à venir : celles déjà faites gardent le leur.</summary>
    public void FixerPrix(Montant? prix)
    {
        if (Type == TypeSession.Cours && prix is not null)
        {
            throw new InvalidOperationException("Le prix d'un cours vient des tarifs de la langue, pas de la session.");
        }

        if (prix == Montant.Zero)
        {
            throw new ArgumentException("Le prix de la préparation doit être strictement positif.", nameof(prix));
        }

        Prix = prix;
    }

    /// <summary>Confie la session à un enseignant, ou la laisse sans (null). L'Application vérifie qui il est.</summary>
    public void ConfierA(Guid? enseignantId) => EnseignantId = enseignantId;

    /// <summary>L'emploi du temps : le créneau et les jours de cours. L'un et l'autre peuvent attendre.</summary>
    public void DefinirEmploiDuTemps(Guid? creneauId, IEnumerable<DayOfWeek> jours)
    {
        List<DayOfWeek> distincts = jours.Distinct().OrderBy(j => ((int)j + 6) % 7).ToList();
        if (distincts.Any(j => !Enum.IsDefined(j)))
        {
            throw new ArgumentException("Un des jours de cours est inconnu.", nameof(jours));
        }

        CreneauId = creneauId;
        _jours.Clear();
        _jours.AddRange(distincts);
    }

    public void FermerInscriptions()
    {
        if (InscriptionsFermees)
        {
            throw new InvalidOperationException("Les inscriptions à cette session sont déjà fermées.");
        }

        InscriptionsFermees = true;
    }

    public void RouvrirInscriptions()
    {
        if (!InscriptionsFermees)
        {
            throw new InvalidOperationException("Les inscriptions à cette session sont déjà ouvertes.");
        }

        InscriptionsFermees = false;
    }

    /// <summary>
    /// Le même cours (ou la même préparation), dans le même site et aux mêmes dates : seul le créneau change.
    /// C'est la condition pour qu'un inscrit passe de l'une à l'autre.
    /// </summary>
    public bool EstLaMemeAUnAutreCreneau(Session autre) =>
        Id != autre.Id
        && (SiteId, Type, LangueId, Niveau, ExamenId) == (autre.SiteId, autre.Type, autre.LangueId, autre.Niveau, autre.ExamenId)
        && (DateDebut, DateFin) == (autre.DateDebut, autre.DateFin);

    public bool EstComplete(int placesPrises) => Places is int places && placesPrises >= places;

    /// <summary>
    /// Pourquoi on ne peut pas (ou plus) s'inscrire ce jour-là, dit simplement ; null si la session accepte encore du monde.
    /// </summary>
    /// <param name="placesPrises">Les inscriptions actives et suspendues : un dossier terminé libère sa place.</param>
    public string? RefusInscription(DateOnly jour, int placesPrises)
    {
        if (InscriptionsFermees)
        {
            return "Les inscriptions à cette session sont fermées.";
        }

        if (jour > DernierJourInscription)
        {
            return JoursRetardAdmis == 0
                ? $"Cette session a commencé le {DateDebut:dd/MM/yyyy} et n'admet pas de retardataire."
                : $"Cette session a commencé le {DateDebut:dd/MM/yyyy} : les retardataires étaient admis jusqu'au {DernierJourInscription:dd/MM/yyyy}.";
        }

        if (EstComplete(placesPrises))
        {
            return $"Cette session est complète ({Places} place{(Places > 1 ? "s" : string.Empty)}) : ajoutez des places ou choisissez une autre session.";
        }

        if (Type == TypeSession.Preparation && Prix is null)
        {
            return "Cette préparation n'a pas encore de prix : le directeur doit le fixer avant la première inscription.";
        }

        return null;
    }

    private static void VerifierDates(DateOnly debut, DateOnly fin, int joursRetardAdmis)
    {
        if (debut == default)
        {
            throw new ArgumentException("La date de début de la session est obligatoire.", nameof(debut));
        }

        if (fin <= debut)
        {
            throw new ArgumentException("La session doit finir après avoir commencé.", nameof(fin));
        }

        if (fin.DayNumber - debut.DayNumber > 7 * Inscription.MaxSemaines)
        {
            throw new ArgumentException($"Une session dure au plus {Inscription.MaxSemaines} semaines.", nameof(fin));
        }

        if (joursRetardAdmis < 0 || joursRetardAdmis >= fin.DayNumber - debut.DayNumber)
        {
            throw new ArgumentException(
                "Le nombre de jours de retard admis doit être positif et plus court que la session.", nameof(joursRetardAdmis));
        }
    }
}
