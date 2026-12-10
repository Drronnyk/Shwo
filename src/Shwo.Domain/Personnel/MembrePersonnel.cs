using Shwo.Domain.Common;
using Shwo.Domain.ValueObjects;

namespace Shwo.Domain.Personnel;

/// <summary>
/// Une personne qui travaille au centre : directeur, secrétaire ou enseignant.
/// </summary>
/// <remarks>
/// C'est sa fiche, pas son compte de connexion : un enseignant peut être enregistré sans accéder à Shwo.
/// Le compte, quand il existe, est un détail de l'Infrastructure (ASP.NET Core Identity).
/// </remarks>
public sealed class MembrePersonnel : Entite
{
    public const int LongueurMaxNom = 100;
    public const int LongueurMaxEmail = 254;

    private readonly List<Guid> _languesEnseignees = [];

    public string Nom { get; private set; }

    public string Prenom { get; private set; }

    public Telephone Telephone { get; private set; }

    public string? Email { get; private set; }

    public RolePersonnel Role { get; private set; }

    /// <summary>Le site de travail. Null pour un directeur, qui les voit tous.</summary>
    public Guid? SiteId { get; private set; }

    /// <summary>Pour un enseignant : les langues qu'il enseigne (au moins une). Vide pour les autres postes.</summary>
    public IReadOnlyList<Guid> LanguesEnseignees => _languesEnseignees;

    /// <summary>Le moment où la fiche a été enregistrée.</summary>
    public DateTimeOffset ArriveLe { get; private set; }

    /// <summary>
    /// Faux quand la personne a quitté le centre. On garde la fiche au lieu de l'effacer :
    /// son nom reste lisible dans l'historique.
    /// </summary>
    public bool Actif { get; private set; }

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
    }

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

    private void RemplacerLangues(List<Guid> langues)
    {
        _languesEnseignees.Clear();
        _languesEnseignees.AddRange(langues);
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
}
