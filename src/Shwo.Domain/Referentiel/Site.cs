using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Referentiel;

/// <summary>
/// Un lieu physique du centre, par exemple « Douala Akwa », avec son adresse, son téléphone, son responsable
/// et ses horaires d'ouverture.
/// </summary>
/// <remarks>
/// Un site n'est jamais supprimé : on le ferme. Fermé, il n'accepte plus de nouvelles inscriptions ni de nouveaux
/// comptes, mais ses apprenants, dossiers et paiements restent consultables.
/// </remarks>
public sealed class Site : Entite
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxVille = 100;
    public const int LongueurMaxAdresse = 200;

    /// <summary>Le pays d'un site quand on n'en précise pas : Shwo est né pour les centres du Cameroun.</summary>
    public const string PaysParDefaut = "CM";

    private readonly List<HoraireOuverture> _horaires = [];

    public string Nom { get; private set; }

    public string Ville { get; private set; }

    /// <summary>Le code ISO 3166-1 du pays, en majuscules (« CM »). Le navigateur en donne le nom et le drapeau.</summary>
    public string Pays { get; private set; }

    /// <summary>Le quartier, la rue, un repère (« Rue Joss, face à la pharmacie »).</summary>
    public string? Adresse { get; private set; }

    public Telephone? Telephone { get; private set; }

    /// <summary>Le point exact du site sur la carte. Null tant que personne ne l'a placé.</summary>
    public PositionGeographique? Position { get; private set; }

    /// <summary>Le membre du personnel qui dirige le site au quotidien. Null si personne n'est désigné.</summary>
    public Guid? ResponsableId { get; private set; }

    /// <summary>Faux quand le site est fermé : plus de nouvelles inscriptions ni de nouveaux comptes.</summary>
    public bool Actif { get; private set; }

    /// <summary>Les jours d'ouverture, du lundi au dimanche. Un jour absent est un jour de fermeture.</summary>
    public IReadOnlyList<HoraireOuverture> Horaires => _horaires.OrderBy(h => h.RangDansLaSemaine).ToList();

    private Site(string nom, string ville, string pays)
    {
        Nom = nom;
        Ville = ville;
        Pays = pays;
        Actif = true;
    }

    public static Site Creer(string nom, string ville, string pays = PaysParDefaut)
    {
        return new Site(
            Garde.TexteObligatoire(nom, "Le nom du site", LongueurMaxNom, nameof(nom)),
            Garde.TexteObligatoire(ville, "La ville du site", LongueurMaxVille, nameof(ville)),
            NormaliserPays(pays));
    }

    public void Renommer(string nom)
    {
        Nom = Garde.TexteObligatoire(nom, "Le nom du site", LongueurMaxNom, nameof(nom));
    }

    /// <summary>
    /// Change le nom et la ville. Les deux sont vérifiés avant d'être appliqués :
    /// une ville invalide ne laisse pas un site à moitié modifié.
    /// </summary>
    public void Modifier(string nom, string ville)
    {
        string nouveauNom = Garde.TexteObligatoire(nom, "Le nom du site", LongueurMaxNom, nameof(nom));
        string nouvelleVille = Garde.TexteObligatoire(ville, "La ville du site", LongueurMaxVille, nameof(ville));

        Nom = nouveauNom;
        Ville = nouvelleVille;
    }

    /// <summary>Remplace l'adresse et le téléphone. Un champ vide efface l'ancienne valeur.</summary>
    public void ModifierCoordonnees(string? adresse, Telephone? telephone)
    {
        string? adresseValide = string.IsNullOrWhiteSpace(adresse)
            ? null
            : Garde.TexteObligatoire(adresse, "L'adresse du site", LongueurMaxAdresse, nameof(adresse));

        Adresse = adresseValide;
        Telephone = telephone;
    }

    /// <summary>
    /// Dit où est le site, du plus large au plus précis : pays, ville, point sur la carte. Les trois changent ensemble,
    /// pour qu'un site qui déménage ne garde pas son ancien point. Sans point (null), il n'est plus sur la carte.
    /// </summary>
    public void Localiser(string pays, string ville, PositionGeographique? position)
    {
        string nouveauPays = NormaliserPays(pays);
        string nouvelleVille = Garde.TexteObligatoire(ville, "La ville du site", LongueurMaxVille, nameof(ville));

        Pays = nouveauPays;
        Ville = nouvelleVille;
        Position = position;
    }

    private static string NormaliserPays(string? pays)
    {
        string code = pays?.Trim().ToUpperInvariant() ?? string.Empty;
        return code.Length == 2 && code.All(char.IsAsciiLetterUpper)
            ? code
            : throw new ArgumentException("Le pays du site doit être un code de deux lettres, comme CM.", nameof(pays));
    }

    /// <summary>Désigne le responsable du site, ou n'en désigne plus (null). L'Application vérifie qui il est.</summary>
    public void DefinirResponsable(Guid? membreId)
    {
        ResponsableId = membreId;
    }

    /// <summary>
    /// Remplace tous les horaires. Un jour n'a qu'un horaire ; une liste vide efface tout.
    /// Tout est vérifié avant d'être appliqué : une erreur laisse les anciens horaires en place.
    /// </summary>
    public void DefinirHoraires(IEnumerable<HoraireOuverture> horaires)
    {
        List<HoraireOuverture> nouveaux = horaires.ToList();
        DayOfWeek? enDouble = nouveaux.GroupBy(h => h.Jour).Where(g => g.Count() > 1).Select(g => (DayOfWeek?)g.Key).FirstOrDefault();
        if (enDouble is DayOfWeek jour)
        {
            throw new ArgumentException($"Le {HoraireOuverture.NomDuJour(jour)} a deux horaires : un seul par jour.", nameof(horaires));
        }

        _horaires.Clear();
        _horaires.AddRange(nouveaux);
    }

    /// <summary>Ferme le site : plus de nouvelles inscriptions ni de nouveaux comptes. Ses données restent.</summary>
    public void Fermer()
    {
        Actif = false;
    }

    public void Rouvrir()
    {
        Actif = true;
    }
}
