using Microsoft.AspNetCore.Identity;

namespace Shwo.Infrastructure.Identite;

/// <summary>
/// Un compte du personnel. Ce n'est pas une entité du domaine : c'est un détail technique
/// d'ASP.NET Core Identity (hachage du mot de passe, verrouillage…), d'où sa place ici.
/// </summary>
/// <remarks>
/// UserName vaut l'Id du compte, pas l'adresse : Identity l'exige unique sur toute la base, alors qu'une même adresse
/// peut avoir un compte dans plusieurs centres.
/// </remarks>
public sealed class Utilisateur : IdentityUser<Guid>
{
    /// <summary>Le centre de langues du compte. Il ne voit que les données de ce centre.</summary>
    public Guid CentreId { get; set; }

    /// <summary>Le site de rattachement. Null pour le directeur, qui voit tous les sites.</summary>
    public Guid? SiteId { get; set; }

    /// <summary>
    /// Faux quand le directeur a désactivé le compte (départ du centre…). On garde le compte au lieu
    /// de le supprimer : son e-mail reste dans les journaux et ne peut pas être réattribué par erreur.
    /// </summary>
    public bool Actif { get; set; } = true;

    /// <summary>Pour un compte apprenant (US-12) : l'apprenant dont c'est l'espace. Null pour le personnel.</summary>
    public Guid? ApprenantId { get; set; }

    /// <summary>
    /// Vrai pour qui administre la plateforme (ouvrir, suspendre des centres). Ce n'est pas un rôle :
    /// le compte garde le sien (Directeur de son centre), et ce drapeau s'y ajoute.
    /// </summary>
    public bool EstAdministrateurPlateforme { get; set; }

    /// <summary>
    /// L'identifiant (« sub ») du compte Google lié à la première connexion avec Google. Il ne change jamais,
    /// même si l'adresse Gmail change : c'est lui qui retrouve le compte ensuite. Null tant qu'aucun lien.
    /// </summary>
    public string? GoogleSujet { get; set; }

    /// <summary>
    /// Pour un compte du personnel invité depuis sa fiche : ce membre. Null pour les comptes créés avant
    /// l'invitation, que l'on retrouve alors par l'adresse de la fiche.
    /// </summary>
    public Guid? MembrePersonnelId { get; set; }

    /// <summary>
    /// Le nom saisi par le directeur en acceptant son invitation, pour le saluer. Null pour les autres comptes :
    /// le personnel et les apprenants ont le leur sur leur fiche.
    /// </summary>
    public string? Nom { get; set; }

    /// <summary>
    /// L'empreinte SHA-256 du jeton de l'invitation en cours. Le jeton lui-même n'est que dans l'e-mail :
    /// quelqu'un qui lirait la base ne pourrait pas s'en servir. Null quand aucune invitation n'attend.
    /// </summary>
    public string? InvitationEmpreinte { get; set; }

    public DateTimeOffset? InvitationEnvoyeeLe { get; set; }

    public DateTimeOffset? InvitationExpireLe { get; set; }

    /// <summary>L'empreinte SHA-256 du jeton « mot de passe oublié » en cours. Null quand aucun lien n'attend.</summary>
    public string? ReinitialisationEmpreinte { get; set; }

    /// <summary>La dernière demande de lien : on n'en renvoie pas un autre tout de suite après.</summary>
    public DateTimeOffset? ReinitialisationDemandeeLe { get; set; }

    public DateTimeOffset? ReinitialisationExpireLe { get; set; }

    /// <summary>
    /// Le tampon de sécurité du compte lors de sa dernière connexion où la même adresse avait, dans un autre centre,
    /// un compte au mot de passe différent. Voir ServiceIdentite.VerifierAsync.
    /// </summary>
    public string? TamponDerniereConnexion { get; set; }
}
