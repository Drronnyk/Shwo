using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Une langue enseignée par le centre, identifiée par son code ISO 639-1 (ex. « en »).
/// </summary>
/// <remarks>
/// La langue est commune à tout le centre : on la crée une fois, avec ses niveaux, leur durée
/// et ses frais d'inscription, puis on l'active site par site. Le prix de chaque niveau, lui,
/// dépend du site : ce sont les tarifs.
/// </remarks>
public sealed class Langue : Entite
{
    public const int LongueurMaxNom = 50;
    public const int LongueurMaxDescription = 500;

    /// <summary>Le violet de Shwo (--violet-500), tant que le directeur n'a pas choisi.</summary>
    public const string CouleurParDefaut = "#6439d2";

    /// <summary>
    /// Le drapeau proposé quand le code de la langue n'est pas celui d'un pays :
    /// l'anglais (« en ») n'a pas de pays « en », on prend le Royaume-Uni.
    /// </summary>
    private static readonly Dictionary<string, string> DrapeauxParCode = new()
    {
        ["en"] = "gb",
        ["ar"] = "sa",
        ["zh"] = "cn",
        ["ja"] = "jp",
        ["ko"] = "kr",
        ["sw"] = "tz",
        ["el"] = "gr",
        ["he"] = "il",
        ["hi"] = "in",
        ["fa"] = "ir",
        ["uk"] = "ua",
        ["vi"] = "vn",
        ["da"] = "dk",
        ["sv"] = "se",
        ["cs"] = "cz",
    };

    private readonly List<NiveauLangue> _niveaux = [];
    private readonly List<Guid> _sitesActifs = [];

    public string Nom { get; private set; }

    public string Code { get; private set; }

    /// <summary>Le code pays du drapeau affiché (ISO 3166-1, ex. « gb »), en minuscules.</summary>
    public string Drapeau { get; private set; }

    /// <summary>La couleur de la langue dans les cartes et les graphiques, au format « #rrggbb ».</summary>
    public string Couleur { get; private set; }

    public string? Description { get; private set; }

    /// <summary>
    /// Les frais d'inscription de la langue, payés une seule fois au début de chaque inscription.
    /// Copiés dans l'inscription : les changer ne touche pas les inscriptions déjà faites.
    /// </summary>
    public Montant FraisInscription { get; private set; }

    /// <summary>Les niveaux proposés, dans l'ordre du CECRL (A1 d'abord).</summary>
    public IReadOnlyList<NiveauLangue> Niveaux => _niveaux.OrderBy(n => n.Niveau).ToList();

    /// <summary>Les sites où la langue est enseignée.</summary>
    public IReadOnlyList<Guid> SitesActifs => _sitesActifs;

    /// <summary>Constructeur réservé à EF Core.</summary>
    private Langue()
    {
        Nom = null!;
        Code = null!;
        Drapeau = null!;
        Couleur = null!;
        FraisInscription = null!;
    }

    private Langue(string nom, string code, string drapeau, string couleur, string? description, Montant fraisInscription)
    {
        Nom = nom;
        Code = code;
        Drapeau = drapeau;
        Couleur = couleur;
        Description = description;
        FraisInscription = fraisInscription;
    }

    public static Langue Creer(
        string nom,
        string code,
        string? drapeau = null,
        string? couleur = null,
        string? description = null,
        Montant? fraisInscription = null)
    {
        string codeValide = NormaliserCode(code);

        return new Langue(
            Garde.TexteObligatoire(nom, "Le nom de la langue", LongueurMaxNom, nameof(nom)),
            codeValide,
            NormaliserDrapeau(drapeau, codeValide),
            NormaliserCouleur(couleur),
            NormaliserDescription(description),
            fraisInscription ?? Montant.Zero);
    }

    /// <summary>
    /// Change le nom affiché. Le code ISO, lui, ne change pas : c'est l'identité de la langue
    /// (« en » reste l'anglais). Un code faux se corrige en créant une nouvelle langue.
    /// </summary>
    public void Renommer(string nom)
    {
        Nom = Garde.TexteObligatoire(nom, "Le nom de la langue", LongueurMaxNom, nameof(nom));
    }

    /// <summary>Corrige les informations de la langue, sauf le code. Tout est vérifié avant d'être appliqué.</summary>
    public void Modifier(string nom, string? drapeau, string? couleur, string? description, Montant fraisInscription)
    {
        ArgumentNullException.ThrowIfNull(fraisInscription);
        string nomValide = Garde.TexteObligatoire(nom, "Le nom de la langue", LongueurMaxNom, nameof(nom));
        string drapeauValide = NormaliserDrapeau(drapeau, Code);
        string couleurValide = NormaliserCouleur(couleur);
        string? descriptionValide = NormaliserDescription(description);

        Nom = nomValide;
        Drapeau = drapeauValide;
        Couleur = couleurValide;
        Description = descriptionValide;
        FraisInscription = fraisInscription;
    }

    /// <summary>
    /// Remplace les niveaux proposés, leur durée, leur description et leurs livres compris. Tout est vérifié d'abord : un niveau en double
    /// ou une durée impossible ne laisse pas la liste à moitié changée.
    /// </summary>
    public void DefinirNiveaux(
        IEnumerable<(Niveau Niveau, int DureeSemaines, string? Description, IReadOnlyList<Guid> LivresCompris)> niveaux)
    {
        ArgumentNullException.ThrowIfNull(niveaux);

        List<NiveauLangue> nouveaux = [];
        foreach ((Niveau niveau, int semaines, string? description, IReadOnlyList<Guid> livres) in niveaux)
        {
            if (nouveaux.Any(n => n.Niveau == niveau))
            {
                throw new ArgumentException($"Le niveau {niveau} apparaît deux fois.", nameof(niveaux));
            }

            nouveaux.Add(NiveauLangue.Creer(niveau, semaines, description, livres));
        }

        _niveaux.Clear();
        _niveaux.AddRange(nouveaux);
    }

    /// <summary>Les niveaux, leur durée et leur description, sans livre compris.</summary>
    public void DefinirNiveaux(IEnumerable<(Niveau Niveau, int DureeSemaines, string? Description)> niveaux)
    {
        ArgumentNullException.ThrowIfNull(niveaux);
        DefinirNiveaux(niveaux.Select(n => (n.Niveau, n.DureeSemaines, n.Description, (IReadOnlyList<Guid>)[])));
    }

    /// <summary>Les niveaux et leur durée, sans description.</summary>
    public void DefinirNiveaux(IEnumerable<(Niveau Niveau, int DureeSemaines)> niveaux)
    {
        ArgumentNullException.ThrowIfNull(niveaux);
        DefinirNiveaux(niveaux.Select(n => (n.Niveau, n.DureeSemaines, (string?)null)));
    }

    public bool Propose(Niveau niveau) => _niveaux.Any(n => n.Niveau == niveau);

    /// <summary>La durée du niveau en semaines, ou null si la langue ne le propose pas.</summary>
    public int? DureeEnSemaines(Niveau niveau) => _niveaux.SingleOrDefault(n => n.Niveau == niveau)?.DureeSemaines;

    /// <summary>Les documents compris dans les frais de ce niveau.</summary>
    public IReadOnlyList<Guid> LivresCompris(Niveau niveau) =>
        _niveaux.SingleOrDefault(n => n.Niveau == niveau)?.LivresCompris ?? [];

    /// <summary>Ouvre la langue sur un site. Sans effet si c'est déjà fait.</summary>
    public void ActiverSur(Guid siteId)
    {
        Garde.IdObligatoire(siteId, "Le site", nameof(siteId));

        if (!_sitesActifs.Contains(siteId))
        {
            _sitesActifs.Add(siteId);
        }
    }

    /// <summary>
    /// Ferme la langue sur un site : plus de nouvelle inscription. Les inscriptions en cours continuent.
    /// </summary>
    public void DesactiverSur(Guid siteId)
    {
        _sitesActifs.Remove(siteId);
    }

    public bool EstActiveSur(Guid siteId) => _sitesActifs.Contains(siteId);

    private static string NormaliserCode(string? code)
    {
        string texte = code?.Trim() ?? string.Empty;

        if (texte.Length != 2 || !texte.All(char.IsAsciiLetter))
        {
            throw new ArgumentException(
                "Le code de la langue doit contenir exactement 2 lettres (code ISO 639-1, ex. « en »).",
                nameof(code));
        }

        return texte.ToLowerInvariant();
    }

    private static string NormaliserDrapeau(string? drapeau, string code)
    {
        if (string.IsNullOrWhiteSpace(drapeau))
        {
            return DrapeauxParCode.GetValueOrDefault(code, code);
        }

        string texte = drapeau.Trim();
        if (texte.Length != 2 || !texte.All(char.IsAsciiLetter))
        {
            throw new ArgumentException(
                "Le drapeau doit être un code pays de 2 lettres (ISO 3166-1, ex. « gb »).", nameof(drapeau));
        }

        return texte.ToLowerInvariant();
    }

    private static string NormaliserCouleur(string? couleur)
    {
        if (string.IsNullOrWhiteSpace(couleur))
        {
            return CouleurParDefaut;
        }

        string texte = couleur.Trim();
        if (texte.Length != 7 || texte[0] != '#' || !texte[1..].All(char.IsAsciiHexDigit))
        {
            throw new ArgumentException("La couleur doit être au format « #rrggbb » (ex. « #6439d2 »).", nameof(couleur));
        }

        return texte.ToLowerInvariant();
    }

    private static string? NormaliserDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return null;
        }

        return Garde.TexteObligatoire(description, "La description", LongueurMaxDescription, nameof(description));
    }
}
