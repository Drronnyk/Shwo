using Shwo.Domain.Common;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Centres;

/// <summary>
/// Un centre de langues client de Shwo (le « tenant ») : il possède un ou plusieurs sites,
/// ses langues, ses apprenants, son personnel et sa caisse, sans jamais voir ceux d'un autre centre.
/// </summary>
/// <remarks>
/// Ses coordonnées et ses mentions s'impriment sur les reçus à la place de « Shwo ».
/// Un centre n'est jamais supprimé : on le suspend, et ses données restent intactes.
/// </remarks>
public sealed class Centre : Entite
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxAdresse = 200;
    public const int LongueurMaxEmail = 254;
    public const int LongueurMaxMentionsRecu = 500;
    public const int LongueurMaxNumeroOfficiel = 50;
    public const int LongueurMaxMessageRelance = 1000;

    public string Nom { get; private set; }

    public string? Adresse { get; private set; }

    public Telephone? Telephone { get; private set; }

    public string? Email { get; private set; }

    /// <summary>Le petit texte en bas des reçus (conditions de remboursement…).</summary>
    public string? MentionsRecu { get; private set; }

    /// <summary>La mise en page des reçus : classique tant que le centre n'en choisit pas une autre.</summary>
    public StyleRecu StyleRecu { get; private set; } = StyleRecu.Classique;

    /// <summary>Le numéro d'agrément du centre, imprimé en tête des documents. Null : rien ne s'imprime.</summary>
    public string? NumeroAgrement { get; private set; }

    /// <summary>Le numéro de contribuable (NIU), imprimé en tête des documents. Null : rien ne s'imprime.</summary>
    public string? NumeroContribuable { get; private set; }

    /// <summary>Le texte des relances rédigé par le centre, avec ses mots à remplacer ({montant}…). Null : le texte proposé par Shwo.</summary>
    public string? MessageRelance { get; private set; }

    public DateTimeOffset CreeLe { get; private set; }

    /// <summary>Le logo imprimé sur les reçus. Null : les reçus portent le logo de Shwo.</summary>
    public Logo? Logo { get; private set; }

    /// <summary>Le moment du dernier import du logo : il sert aussi à rafraîchir l'image dans les navigateurs.</summary>
    public DateTimeOffset? LogoModifieLe { get; private set; }

    /// <summary>
    /// Les moyens de paiement proposés au guichet, dans l'ordre de l'énumération. Tous au départ, et toujours au moins un.
    /// En retirer un ne touche pas aux paiements déjà reçus.
    /// </summary>
    public IReadOnlyList<ModePaiement> ModesPaiement { get; private set; } = Enum.GetValues<ModePaiement>();

    /// <summary>Faux quand le centre est suspendu : plus personne ne peut s'y connecter.</summary>
    public bool Actif { get; private set; }

    /// <summary>Le forfait du centre et ses dates. Null : un centre ouvert avant les abonnements, qui garde tous ses accès.</summary>
    public Abonnement? Abonnement { get; private set; }

    /// <summary>
    /// Le jour du dernier rappel d'échéance envoyé au directeur. Il suffit à savoir lequel des trois rappels reste à faire,
    /// et une nouvelle échéance redonne droit aux siens sans rien remettre à zéro.
    /// </summary>
    public DateOnly? DernierRappelLe { get; private set; }

    /// <summary>Les e-mails envoyés aux apprenants pendant <see cref="MoisDesEmails"/>, pour la limite mensuelle du forfait.</summary>
    public int EmailsDuMois { get; private set; }

    /// <summary>Le premier jour du mois compté. Null : aucun e-mail envoyé.</summary>
    public DateOnly? MoisDesEmails { get; private set; }

    private Centre(string nom, DateTimeOffset creeLe)
    {
        Nom = nom;
        CreeLe = creeLe;
        Actif = true;
    }

    public static Centre Creer(string nom, DateTimeOffset creeLe)
    {
        return new Centre(ValiderNom(nom), creeLe);
    }

    /// <summary>
    /// Remplace le nom et les coordonnées imprimées sur les reçus. Un champ vide efface l'ancienne valeur.
    /// Tout est vérifié avant d'être appliqué : une erreur ne laisse pas le centre à moitié modifié.
    /// </summary>
    public void ModifierInformations(string nom, string? adresse, Telephone? telephone, string? email, string? mentionsRecu)
    {
        string nomValide = ValiderNom(nom);
        string? adresseValide = TexteFacultatif(adresse, "L'adresse du centre", LongueurMaxAdresse, nameof(adresse));
        string? emailValide = Garde.EmailFacultatif(email, LongueurMaxEmail, nameof(email));
        string? mentionsValides = TexteFacultatif(mentionsRecu, "Les mentions du reçu", LongueurMaxMentionsRecu, nameof(mentionsRecu));

        Nom = nomValide;
        Adresse = adresseValide;
        Telephone = telephone;
        Email = emailValide;
        MentionsRecu = mentionsValides;
    }

    /// <summary>
    /// Remplace les numéros officiels du centre. Un champ vide efface l'ancienne valeur. Leur format n'est pas contrôlé :
    /// il dépend de l'administration qui les délivre, et un numéro valide ne doit jamais être refusé.
    /// </summary>
    public void ModifierMentionsLegales(string? numeroAgrement, string? numeroContribuable)
    {
        string? agrementValide = TexteFacultatif(numeroAgrement, "Le numéro d'agrément", LongueurMaxNumeroOfficiel, nameof(numeroAgrement));
        string? contribuableValide = TexteFacultatif(
            numeroContribuable, "Le numéro de contribuable", LongueurMaxNumeroOfficiel, nameof(numeroContribuable));

        NumeroAgrement = agrementValide;
        NumeroContribuable = contribuableValide;
    }

    /// <summary>Remplace le texte des relances. Un texte vide revient à celui de Shwo.</summary>
    public void ModifierMessageRelance(string? message)
    {
        MessageRelance = TexteFacultatif(message, "Le message de relance", LongueurMaxMessageRelance, nameof(message));
    }

    public void ChoisirStyleRecu(StyleRecu style)
    {
        if (!Enum.IsDefined(style))
        {
            throw new ArgumentException("Le style de reçu est inconnu.", nameof(style));
        }

        StyleRecu = style;
    }

    public void ChoisirModesPaiement(IEnumerable<ModePaiement> modes)
    {
        ArgumentNullException.ThrowIfNull(modes);

        ModePaiement[] choisis = [.. modes.Distinct().Order()];
        if (choisis.Length == 0)
        {
            throw new ArgumentException("Gardez au moins un moyen de paiement.", nameof(modes));
        }

        if (!choisis.All(Enum.IsDefined))
        {
            throw new ArgumentException("Le mode de paiement est inconnu.", nameof(modes));
        }

        ModesPaiement = choisis;
    }

    public bool Accepte(ModePaiement mode) => ModesPaiement.Contains(mode);

    public void DefinirLogo(Logo logo, DateTimeOffset le)
    {
        ArgumentNullException.ThrowIfNull(logo);
        Logo = logo;
        LogoModifieLe = le;
    }

    public void RetirerLogo()
    {
        Logo = null;
        LogoModifieLe = null;
    }

    /// <summary>Ferme l'accès au centre, par exemple faute de paiement de l'abonnement. Sans effet s'il l'est déjà.</summary>
    public void Suspendre()
    {
        Actif = false;
    }

    public void Reactiver()
    {
        Actif = true;
    }

    /// <summary>Donne un abonnement au centre, ou remplace le précédent (renouvellement, changement de forfait).</summary>
    public void Abonner(Abonnement abonnement)
    {
        ArgumentNullException.ThrowIfNull(abonnement);
        Abonnement = abonnement;
    }

    /// <summary>
    /// Vrai si un des rappels prévus (à sept jours, à trois jours, la veille) est arrivé à sa date sans être parti.
    /// Un rappel manqué se rattrape les jours suivants ; plusieurs manqués n'en font qu'un.
    /// </summary>
    public bool RappelAEnvoyer(DateOnly aujourdHui) =>
        Actif
        && Abonnement is Abonnement a
        && a.EtatLe(aujourdHui) == EtatAbonnement.BientotFini
        && Abonnement.JoursDesRappels
            .Select(jours => a.Fin.AddDays(-jours))
            .Any(prevu => prevu <= aujourdHui && (DernierRappelLe is null || DernierRappelLe < prevu));

    public void NoterRappelEnvoye(DateOnly le)
    {
        DernierRappelLe = le;
    }

    /// <summary>Compte un e-mail envoyé ce jour-là. Un nouveau mois repart de zéro.</summary>
    public void CompterEmail(DateOnly le)
    {
        EmailsDuMois = EmailsEnvoyesEn(le) + 1;
        MoisDesEmails = PremierDuMois(le);
    }

    /// <summary>Combien d'e-mails sont partis pendant le mois de ce jour.</summary>
    public int EmailsEnvoyesEn(DateOnly jour) => MoisDesEmails == PremierDuMois(jour) ? EmailsDuMois : 0;

    private static DateOnly PremierDuMois(DateOnly jour) => new(jour.Year, jour.Month, 1);

    private static string ValiderNom(string? nom) =>
        Garde.TexteObligatoire(nom, "Le nom du centre", LongueurMaxNom, nameof(nom));

    private static string? TexteFacultatif(string? valeur, string libelle, int longueurMax, string nomParametre) =>
        string.IsNullOrWhiteSpace(valeur) ? null : Garde.TexteObligatoire(valeur, libelle, longueurMax, nomParametre);
}
