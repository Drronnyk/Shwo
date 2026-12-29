using Shwo.Application.Common;

namespace Shwo.Application.Abstractions;

/// <summary>Qui est connecté : ce qu'on met dans le jeton et ce que les cas d'usage consultent.</summary>
/// <param name="ApprenantId">Pour un compte apprenant : l'apprenant dont c'est l'espace. Null pour le personnel.</param>
/// <param name="CentreId">Le centre de langues du compte : il ne voit que les données de ce centre.</param>
/// <param name="EstAdministrateurPlateforme">
/// Vrai pour qui administre la plateforme (créer, suspendre des centres). Ce n'est pas un rôle : le compte garde
/// le sien (Directeur de son centre), et ce drapeau s'y ajoute.
/// </param>
/// <param name="Nom">Prénom et nom, pour le menu du compte et les initiales. Null quand Shwo ne les connaît pas.</param>
/// <param name="Prenom">Le prénom seul : c'est lui qu'on salue. Null aussi pour un directeur activé avant qu'il soit demandé.</param>
public sealed record UtilisateurConnecte(
    Guid Id, string Email, string Role, Guid? SiteId, Guid? ApprenantId = null, Guid? CentreId = null,
    bool EstAdministrateurPlateforme = false, string? Nom = null, string? Prenom = null);

/// <summary>
/// Un compte dont le mot de passe vient d'être vérifié, avec son tampon de sécurité.
/// Le tampon change à chaque désactivation, changement de rôle ou de mot de passe :
/// un jeton qui porte un ancien tampon n'est plus accepté.
/// </summary>
public sealed record IdentiteVerifiee(UtilisateurConnecte Utilisateur, string Tampon);

/// <summary>Un compte du personnel, tel que le directeur le voit dans la liste.</summary>
/// <param name="MembrePersonnelId">La fiche du personnel liée au compte, quand il vient d'une invitation.</param>
/// <param name="MotDePasseDefini">Faux tant que la personne n'a pas accepté son invitation.</param>
public sealed record CompteDto(
    Guid Id, string Email, string Role, Guid? SiteId, bool Actif, Guid? ApprenantId = null,
    Guid? MembrePersonnelId = null, bool MotDePasseDefini = true, DateTimeOffset? InvitationExpireLe = null);

/// <summary>Le compte de connexion d'un membre du personnel, vu depuis sa fiche.</summary>
/// <param name="MotDePasseDefini">Faux tant que le membre n'a pas accepté son invitation : il ne peut pas se connecter.</param>
public sealed record CompteMembre(
    Guid Id, string Email, bool MotDePasseDefini, bool Actif, DateTimeOffset? InvitationEnvoyeeLe, DateTimeOffset? InvitationExpireLe);

/// <summary>L'invitation que porte un lien encore valable.</summary>
/// <param name="MembrePersonnelId">La fiche de la personne invitée. Null pour le premier directeur d'un centre, qui n'en a pas.</param>
public sealed record InvitationEnAttente(string Email, Guid? MembrePersonnelId);

/// <summary>Le prénom et le nom saisis par la personne invitée, déjà vérifiés.</summary>
public sealed record NomPersonne(string Prenom, string Nom);

/// <summary>Le premier directeur d'un centre, tant qu'il n'a pas accepté son invitation.</summary>
public sealed record DirecteurInvite(Guid Id, string Email);

/// <summary>Un lien « mot de passe oublié » prêt à partir : l'adresse du compte et le jeton en clair.</summary>
public sealed record DemandeReinitialisation(string Email, string Jeton);

/// <summary>
/// Les comptes utilisateurs. L'implémentation (ASP.NET Core Identity) est dans l'Infrastructure :
/// l'Application ne sait pas comment les mots de passe sont hachés ni stockés.
/// </summary>
public interface IServiceIdentite
{
    /// <summary>
    /// Renvoie le compte si l'e-mail et le mot de passe correspondent et que le compte est actif, sinon null.
    /// </summary>
    Task<IdentiteVerifiee?> VerifierAsync(string email, string motDePasse, CancellationToken ct);

    /// <summary>Échoue avec « saisie-invalide » si le mot de passe ne respecte pas les règles.</summary>
    Task<Resultat<Guid>> CreerAsync(string email, string motDePasse, string role, Guid? siteId, CancellationToken ct);

    /// <summary>
    /// Crée le premier directeur d'un centre qui vient d'être ouvert par l'administrateur de la plateforme :
    /// le compte rejoint ce centre-là, pas celui de la personne connectée. Sans mot de passe : il le choisit
    /// lui-même en acceptant son invitation. Sans le drapeau d'administrateur.
    /// </summary>
    Task<Resultat<Guid>> CreerDirecteurInviteAsync(string email, Guid centreId, CancellationToken ct);

    /// <summary>Le directeur de ce centre qui n'a pas encore accepté son invitation. Null si personne n'attend.</summary>
    Task<DirecteurInvite?> TrouverDirecteurInviteAsync(Guid centreId, CancellationToken ct);

    /// <summary>Crée le compte d'un apprenant (rôle Apprenant), rattaché à son site.</summary>
    Task<Resultat<Guid>> CreerCompteApprenantAsync(string email, string motDePasse, Guid apprenantId, Guid siteId, CancellationToken ct);

    Task<bool> CompteApprenantExisteAsync(Guid apprenantId, CancellationToken ct);

    /// <summary>Tous les comptes, triés par e-mail.</summary>
    Task<IReadOnlyList<CompteDto>> ListerAsync(CancellationToken ct);

    Task<CompteDto?> TrouverAsync(Guid id, CancellationToken ct);

    /// <summary>Active ou désactive le compte. Les jetons déjà distribués ne sont plus acceptés.</summary>
    Task DefinirActifAsync(Guid id, bool actif, CancellationToken ct);

    /// <summary>Change le rôle et le site. Les jetons déjà distribués ne sont plus acceptés.</summary>
    Task ChangerRoleAsync(Guid id, string role, Guid? siteId, CancellationToken ct);

    /// <summary>
    /// Remplace le mot de passe sans demander l'ancien (le directeur, pour un oubli).
    /// Échoue avec « saisie-invalide » si le nouveau ne respecte pas les règles.
    /// </summary>
    Task<Resultat<bool>> ReinitialiserMotDePasseAsync(Guid id, string nouveauMotDePasse, CancellationToken ct);

    /// <summary>
    /// Change son propre mot de passe : l'ancien est exigé. Renvoie le compte avec son nouveau tampon,
    /// pour fabriquer un nouveau jeton (l'ancien n'est plus accepté).
    /// </summary>
    Task<Resultat<IdentiteVerifiee>> ChangerMotDePasseAsync(
        Guid id, string ancienMotDePasse, string nouveauMotDePasse, CancellationToken ct);

    /// <summary>
    /// Change son propre nom : celui de la fiche du personnel s'il y en a une, sinon celui du compte.
    /// Refusé à un apprenant, dont le nom est celui de son dossier.
    /// </summary>
    Task<Resultat<IdentiteVerifiee>> ChangerNomAsync(Guid id, NomPersonne nom, CancellationToken ct);

    /// <summary>
    /// Vrai si le compte existe, est actif et que le tampon du jeton est encore le bon. Un centre bloqué se voit ailleurs
    /// (VerifierAbonnement) : la personne doit apprendre pourquoi, pas être déconnectée sans explication.
    /// </summary>
    Task<bool> JetonEncoreValideAsync(Guid id, string tampon, CancellationToken ct);

    /// <summary>
    /// Le compte qui correspond à un compte Google : d'abord celui qui y est déjà lié, sinon celui qui porte
    /// cet e-mail et n'est lié à aucun compte Google. Null si aucun, ou si le compte est désactivé ou
    /// bloqué. Ne crée jamais de compte.
    /// </summary>
    Task<IdentiteVerifiee?> TrouverPourGoogleAsync(string sujetGoogle, string email, CancellationToken ct);

    /// <summary>Lie le compte à ce compte Google, s'il ne l'est pas déjà.</summary>
    Task LierGoogleAsync(Guid id, string sujetGoogle, CancellationToken ct);

    /// <summary>
    /// Le compte du membre dans le centre courant : celui qui lui est lié, sinon un compte du personnel
    /// à l'adresse de sa fiche, créé avant que fiches et comptes soient liés. Null s'il n'en a pas.
    /// </summary>
    Task<CompteMembre?> TrouverCompteDuMembreAsync(Guid membreId, string? emailFiche, CancellationToken ct);

    /// <summary>
    /// Crée le compte d'un membre invité, lié à sa fiche, sans mot de passe : il ne peut pas se connecter
    /// avant d'avoir accepté l'invitation.
    /// </summary>
    Task<Resultat<Guid>> CreerCompteInviteAsync(string email, string role, Guid? siteId, Guid membreId, CancellationToken ct);

    /// <summary>Change l'adresse (et l'identifiant de connexion) du compte.</summary>
    Task<Resultat<bool>> ChangerEmailAsync(Guid id, string email, CancellationToken ct);

    /// <summary>
    /// Fabrique un nouveau jeton d'invitation et le renvoie en clair, pour le lien de l'e-mail. Seule son empreinte
    /// est gardée : la base ne suffit pas pour accepter une invitation. Le jeton précédent ne vaut plus rien.
    /// </summary>
    Task<string> PreparerInvitationAsync(Guid id, DateTimeOffset envoyeeLe, DateTimeOffset expireLe, CancellationToken ct);

    /// <summary>L'invitation de ce jeton, s'il est valable (connu, pas expiré, compte actif). Sinon null.</summary>
    Task<InvitationEnAttente?> TrouverInvitationAsync(string jeton, CancellationToken ct);

    /// <summary>
    /// Pose le mot de passe du compte invité et éteint le jeton. Échoue avec « saisie-invalide » si le jeton
    /// n'est plus valable ou que le mot de passe ne respecte pas les règles.
    /// </summary>
    /// <param name="nom">Gardé sur le compte. Null quand la personne a une fiche : c'est elle qui porte son nom.</param>
    Task<Resultat<bool>> AccepterInvitationAsync(string jeton, string motDePasse, NomPersonne? nom, CancellationToken ct);

    /// <summary>
    /// Fabrique un jeton « mot de passe oublié » pour le compte de cette adresse ; seule son empreinte est gardée.
    /// Null si aucun compte actif avec un mot de passe ne la porte, si son centre est suspendu, ou si un lien a déjà
    /// été demandé après <paramref name="dernierEnvoiAvant"/>.
    /// </summary>
    Task<DemandeReinitialisation?> PreparerReinitialisationAsync(
        string email, DateTimeOffset demandeeLe, DateTimeOffset expireLe, DateTimeOffset dernierEnvoiAvant, CancellationToken ct);

    /// <summary>L'adresse du compte, si le jeton « mot de passe oublié » est encore valable. Sinon null.</summary>
    Task<string?> EmailReinitialisationAsync(string jeton, CancellationToken ct);

    /// <summary>
    /// Remplace le mot de passe, débloque le compte, coupe ses sessions et éteint le jeton. Renvoie l'adresse du compte.
    /// Échoue avec « saisie-invalide » si le jeton n'est plus valable ou que le mot de passe ne respecte pas les règles.
    /// </summary>
    Task<Resultat<string>> ReinitialiserParLienAsync(string jeton, string motDePasse, CancellationToken ct);
}

public sealed record Jeton(string Valeur, DateTimeOffset Expiration);

public interface IGenerateurJeton
{
    Jeton Generer(IdentiteVerifiee identite);
}
