using Shwo.Domain.Common;
using Shwo.Domain.Images;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Personnel;

/// <summary>
/// Une personne qui travaille au centre : directeur, secrétaire ou enseignant.
/// </summary>
/// <remarks>
/// C'est sa fiche, pas son compte de connexion : un enseignant peut être enregistré sans accéder à Shwo.
/// Le compte, quand il existe, est un détail de l'Infrastructure (ASP.NET Core Identity).
/// </remarks>
public sealed class MembrePersonnel : Entite, IAvecPhoto
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxEmail = 254;
    public const int LongueurMaxCertifications = 300;
    public const int AnneesExperienceMax = 60;

    private readonly List<Guid> _languesEnseignees = [];
    private readonly List<NiveauEnseigne> _niveauxEnseignes = [];
    private readonly List<DayOfWeek> _joursDisponibles = [];

    public string Nom { get; private set; }

    public string Prenom { get; private set; }

    public Telephone Telephone { get; private set; }

    public string? Email { get; private set; }

    public RolePersonnel Role { get; private set; }

    /// <summary>Le site de travail. Null pour un directeur, qui les voit tous.</summary>
    public Guid? SiteId { get; private set; }

    /// <summary>Pour un enseignant : les langues qu'il enseigne (au moins une). Vide pour les autres postes.</summary>
    public IReadOnlyList<Guid> LanguesEnseignees => _languesEnseignees;

    /// <summary>
    /// Pour un enseignant : les niveaux qu'il prend, langue par langue. Une langue sans niveau listé
    /// veut dire « tous les niveaux » : c'est le cas tant que le directeur n'a rien précisé.
    /// </summary>
    public IReadOnlyList<NiveauEnseigne> NiveauxEnseignes => _niveauxEnseignes;

    /// <summary>Null sur une fiche créée avant que la pièce soit demandée : elle se complète à la première modification.</summary>
    public PieceIdentite? Piece { get; private set; }

    /// <summary>Null, comme la pièce, sur une fiche ancienne.</summary>
    public Contrat? Contrat { get; private set; }

    public EtatCivil? EtatCivil { get; private set; }

    public NiveauEtudes? NiveauEtudes { get; private set; }

    public int? AnneesExperience { get; private set; }

    /// <summary>Pour un enseignant : ses certifications, en toutes lettres (« DELF B2, Goethe C1 »).</summary>
    public string? Certifications { get; private set; }

    /// <summary>Pour un enseignant : les jours où il peut donner cours, du lundi au dimanche. Vide : non renseigné.</summary>
    public IReadOnlyList<DayOfWeek> JoursDisponibles => _joursDisponibles;

    /// <summary>À ne montrer qu'au directeur.</summary>
    public Paie? Paie { get; private set; }

    public ContactUrgence? Urgence { get; private set; }

    /// <summary>Le moment où la fiche a été enregistrée.</summary>
    public DateTimeOffset ArriveLe { get; private set; }

    /// <summary>
    /// Faux quand la personne a quitté le centre. On garde la fiche au lieu de l'effacer :
    /// son nom reste lisible dans l'historique.
    /// </summary>
    public bool Actif { get; private set; }

    /// <inheritdoc />
    public DateTimeOffset? PhotoModifieeLe { get; private set; }

    private MembrePersonnel(string nom, string prenom, Telephone telephone, string? email, DateTimeOffset arriveLe)
    {
        Nom = nom;
        Prenom = prenom;
        Telephone = telephone;
        Email = email;
        ArriveLe = arriveLe;
        Actif = true;
    }

    public static MembrePersonnel Creer(
        string nom,
        string prenom,
        Telephone telephone,
        string? email,
        RolePersonnel role,
        Guid? siteId,
        IEnumerable<Guid> languesEnseignees,
        DateTimeOffset arriveLe)
    {
        ArgumentNullException.ThrowIfNull(telephone);

        MembrePersonnel membre = new(
            Garde.TexteObligatoire(nom, "Le nom", LongueurMaxNom, nameof(nom)),
            Garde.TexteObligatoire(prenom, "Le prénom", LongueurMaxNom, nameof(prenom)),
            telephone,
            Garde.EmailFacultatif(email, LongueurMaxEmail, nameof(email)),
            arriveLe);

        (Guid? site, List<Guid> langues) = VerifierPoste(role, siteId, languesEnseignees);
        membre.Role = role;
        membre.SiteId = site;
        membre._languesEnseignees.AddRange(langues);

        return membre;
    }

    /// <summary>Corrige la fiche : identité, coordonnées, et pour un enseignant ses langues. Tout est vérifié d'abord.</summary>
    public void Modifier(string nom, string prenom, Telephone telephone, string? email, IEnumerable<Guid> languesEnseignees)
    {
        ExigerActif("modifier");
        ArgumentNullException.ThrowIfNull(telephone);

        string nomValide = Garde.TexteObligatoire(nom, "Le nom", LongueurMaxNom, nameof(nom));
        string prenomValide = Garde.TexteObligatoire(prenom, "Le prénom", LongueurMaxNom, nameof(prenom));
        string? emailValide = Garde.EmailFacultatif(email, LongueurMaxEmail, nameof(email));
        (_, List<Guid> langues) = VerifierPoste(Role, SiteId, languesEnseignees);

        Nom = nomValide;
        Prenom = prenomValide;
        Telephone = telephone;
        Email = emailValide;
        RemplacerLangues(langues);
    }

    /// <summary>
    /// Remplace tout le dossier : pièce, contrat, expérience, paie, personne à prévenir… Tout est vérifié avant de changer
    /// quoi que ce soit. À part de <see cref="Creer"/> : les fiches d'avant n'ont pas de dossier, et restent valables.
    /// </summary>
    public void Completer(DossierPersonnel dossier)
    {
        ExigerActif("compléter la fiche d'");
        ArgumentNullException.ThrowIfNull(dossier);

        if (dossier.Piece is null)
        {
            throw new ArgumentException("La pièce d'identité est obligatoire.", nameof(dossier));
        }

        if (dossier.Contrat is null)
        {
            throw new ArgumentException("Le type de contrat est obligatoire.", nameof(dossier));
        }

        if (dossier.NiveauEtudes is NiveauEtudes n && !Enum.IsDefined(n))
        {
            throw new ArgumentException("Le niveau d'études est inconnu.", nameof(dossier));
        }

        if (dossier.AnneesExperience is < 0 or > AnneesExperienceMax)
        {
            throw new ArgumentException($"Les années d'expérience vont de 0 à {AnneesExperienceMax}.", nameof(dossier));
        }

        string? certifications = Garde.TexteFacultatif(
            dossier.Certifications, "Le texte des certifications", LongueurMaxCertifications, nameof(dossier));
        List<DayOfWeek> jours = (dossier.JoursDisponibles ?? []).Distinct().OrderBy(j => ((int)j + 6) % 7).ToList();
        if (jours.Any(j => !Enum.IsDefined(j)))
        {
            throw new ArgumentException("Un des jours de disponibilité est inconnu.", nameof(dossier));
        }

        Piece = dossier.Piece;
        Contrat = dossier.Contrat;
        EtatCivil = dossier.EtatCivil;
        NiveauEtudes = dossier.NiveauEtudes;
        AnneesExperience = dossier.AnneesExperience;
        Paie = dossier.Paie;
        Urgence = dossier.Urgence;
        _joursDisponibles.Clear();
        Certifications = null;
        if (Role == RolePersonnel.Enseignant)
        {
            Certifications = certifications;
            _joursDisponibles.AddRange(jours);
        }
    }

    /// <summary>En créant son mot de passe, la personne confirme ou corrige son prénom et son nom.</summary>
    public void ChangerNom(string prenom, string nom)
    {
        ExigerActif("changer le nom d'");
        string prenomValide = Garde.TexteObligatoire(prenom, "Le prénom", LongueurMaxNom, nameof(prenom));
        Nom = Garde.TexteObligatoire(nom, "Le nom", LongueurMaxNom, nameof(nom));
        Prenom = prenomValide;
    }

    /// <summary>
    /// L'adresse où envoyer l'invitation à créer son compte : obligatoire et valide, elle remplace celle de la fiche
    /// pour que le membre n'ait qu'une adresse dans Shwo.
    /// </summary>
    public void ChangerEmail(string email)
    {
        ExigerActif("changer l'adresse d'");
        Email = Garde.EmailFacultatif(email, LongueurMaxEmail, nameof(email))
            ?? throw new ArgumentException("L'adresse e-mail est obligatoire.", nameof(email));
    }

    /// <summary>
    /// Une secrétaire mutée à Bastos, un enseignant devenu secrétaire… Le site et les langues suivent le nouveau poste :
    /// un directeur n'a ni site ni langues, une secrétaire n'a pas de langues.
    /// </summary>
    public void ChangerDeRole(RolePersonnel role, Guid? siteId, IEnumerable<Guid> languesEnseignees)
    {
        ExigerActif("changer le poste d'");
        (Guid? site, List<Guid> langues) = VerifierPoste(role, siteId, languesEnseignees);

        Role = role;
        SiteId = site;
        RemplacerLangues(langues);
        if (role != RolePersonnel.Enseignant)
        {
            Certifications = null;
            _joursDisponibles.Clear();
        }
    }

    /// <summary>
    /// Précise les niveaux que l'enseignant prend dans une de ses langues. Une liste vide : tous les niveaux.
    /// </summary>
    public void DefinirNiveaux(Guid langueId, IEnumerable<Niveau> niveaux)
    {
        ExigerActif("préciser les niveaux d'");
        ArgumentNullException.ThrowIfNull(niveaux);

        if (!_languesEnseignees.Contains(langueId))
        {
            throw new InvalidOperationException("Ce membre du personnel n'enseigne pas cette langue.");
        }

        List<Niveau> distincts = niveaux.Distinct().OrderBy(n => n).ToList();
        if (distincts.Any(n => !Enum.IsDefined(n)))
        {
            throw new ArgumentException("Un des niveaux est inconnu.", nameof(niveaux));
        }

        _niveauxEnseignes.RemoveAll(n => n.LangueId == langueId);
        _niveauxEnseignes.AddRange(distincts.Select(n => new NiveauEnseigne(langueId, n)));
    }

    /// <summary>Les niveaux précisés pour cette langue, du plus simple au plus avancé. Vide : tous les niveaux.</summary>
    public IReadOnlyList<Niveau> NiveauxPour(Guid langueId) =>
        _niveauxEnseignes.Where(n => n.LangueId == langueId).Select(n => n.Niveau).OrderBy(n => n).ToList();

    public void Desactiver()
    {
        ExigerActif("désactiver");
        Actif = false;
    }

    public void Reactiver()
    {
        if (Actif)
        {
            throw new InvalidOperationException("Ce membre du personnel est déjà actif.");
        }

        Actif = true;
    }

    private void ExigerActif(string action)
    {
        if (!Actif)
        {
            throw new InvalidOperationException($"Impossible de {action}{(action.EndsWith('\'') ? string.Empty : " ")}un membre du personnel désactivé.");
        }
    }

    /// <summary>Les niveaux d'une langue qu'il n'enseigne plus partent avec elle.</summary>
    private void RemplacerLangues(List<Guid> langues)
    {
        _languesEnseignees.Clear();
        _languesEnseignees.AddRange(langues);
        _niveauxEnseignes.RemoveAll(n => !langues.Contains(n.LangueId));
    }

    /// <summary>Le site et les langues que ce poste exige, ou une ArgumentException.</summary>
    private static (Guid? Site, List<Guid> Langues) VerifierPoste(RolePersonnel role, Guid? siteId, IEnumerable<Guid> langues)
    {
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentException("Le poste est inconnu.", nameof(role));
        }

        if (role == RolePersonnel.Directeur)
        {
            return (null, []);
        }

        Guid site = Garde.IdObligatoire(siteId ?? Guid.Empty, "Le site", nameof(siteId));

        if (role != RolePersonnel.Enseignant)
        {
            return (site, []);
        }

        List<Guid> distinctes = (langues ?? []).Where(l => l != Guid.Empty).Distinct().ToList();
        if (distinctes.Count == 0)
        {
            throw new ArgumentException("Un enseignant enseigne au moins une langue.", nameof(langues));
        }

        return (site, distinctes);
    }

    public void NoterPhoto(DateTimeOffset? modifieeLe)
    {
        ExigerActif("changer la photo d'");
        PhotoModifieeLe = modifieeLe;
    }
}
