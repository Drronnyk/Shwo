namespace Shwo.Application.Securite;

/// <summary>
/// Les rôles du centre. Un utilisateur a exactement un rôle.
/// </summary>
public static class Roles
{
    /// <summary>Gère tout, sur tous les sites : référentiel, comptes, finances.</summary>
    public const string Directeur = "Directeur";

    /// <summary>Gère les apprenants, les inscriptions et les paiements de son site.</summary>
    public const string Secretaire = "Secretaire";

    /// <summary>Consulte, sans rien modifier.</summary>
    public const string Enseignant = "Enseignant";

    /// <summary>
    /// Consulte son propre dossier (US-12), en lecture seule. Son compte est créé par la secrétaire
    /// depuis la fiche de l'apprenant, jamais par la route des comptes du personnel.
    /// </summary>
    public const string Apprenant = "Apprenant";

    /// <summary>Les rôles du personnel : ceux qu'on peut donner avec la gestion des comptes.</summary>
    public static readonly IReadOnlyList<string> Tous = [Directeur, Secretaire, Enseignant];

    /// <summary>Un secrétaire ou un enseignant travaille dans un site ; le directeur, dans tous.</summary>
    public static bool ExigeUnSite(string role) => role != Directeur;
}
