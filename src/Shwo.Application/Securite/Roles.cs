namespace Shwo.Application.Securite;

/// <summary>
/// Les rôles du centre. Un utilisateur a exactement un rôle.
/// Le rôle Apprenant viendra avec le front, quand les apprenants consulteront leur propre situation.
/// </summary>
public static class Roles
{
    /// <summary>Gère tout, sur tous les sites : référentiel, comptes, finances.</summary>
    public const string Directeur = "Directeur";

    /// <summary>Gère les apprenants, les inscriptions et les paiements de son site.</summary>
    public const string Secretaire = "Secretaire";

    /// <summary>Consulte, sans rien modifier.</summary>
    public const string Enseignant = "Enseignant";

    public static readonly IReadOnlyList<string> Tous = [Directeur, Secretaire, Enseignant];

    /// <summary>Un secrétaire ou un enseignant travaille dans un site ; le directeur, dans tous.</summary>
    public static bool ExigeUnSite(string role) => role != Directeur;
}
