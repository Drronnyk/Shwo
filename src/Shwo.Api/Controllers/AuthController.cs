using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Shwo.Api.Common;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Infrastructure.Identite;

namespace Shwo.Api.Controllers;

/// <summary>Changer son propre mot de passe : l'ancien est exigé.</summary>
public sealed record ChangerMotDePasseRequete(string AncienMotDePasse, string NouveauMotDePasse);

/// <summary>Son propre prénom et son propre nom, corrigés dans « Mon compte ».</summary>
public sealed record ChangerNomRequete(string? Prenom, string? Nom);

/// <summary>Ce dont le front a besoin pour afficher le bouton Google. ClientId null : Google n'est pas configuré.</summary>
public sealed record ConfigurationGoogle(string? ClientId);

/// <summary>Le jeton reçu dans le lien de l'e-mail d'invitation.</summary>
public sealed record VerifierInvitationRequete(string? Jeton);

/// <summary>L'adresse du compte dont le mot de passe est oublié.</summary>
public sealed record MotDePasseOublieRequete(string? Email);

/// <summary>Le jeton reçu dans le lien de l'e-mail « mot de passe oublié ».</summary>
public sealed record VerifierReinitialisationRequete(string? Jeton);

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    /// <summary>Se connecter : renvoie un jeton à envoyer ensuite dans l'en-tête « Authorization: Bearer … ».</summary>
    /// <response code="200">Identifiants corrects.</response>
    /// <response code="401">E-mail ou mot de passe incorrect.</response>
    [HttpPost("connexion")]
    [AllowAnonymous]
    [ProducesResponseType<Jeton>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Jeton>> Connexion(
        ConnexionCommande commande,
        [FromServices] SeConnecter seConnecter,
        CancellationToken ct)
    {
        Resultat<Jeton> resultat = await seConnecter.ExecuterAsync(commande, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>L'identifiant client Google, pour afficher le bouton « Se connecter avec Google ».</summary>
    /// <remarks>Ce n'est pas un secret : Google l'affiche de toute façon dans la page. Null : pas de bouton.</remarks>
    [HttpGet("google/configuration")]
    [AllowAnonymous]
    [ProducesResponseType<ConfigurationGoogle>(StatusCodes.Status200OK)]
    public ActionResult<ConfigurationGoogle> ConfigurationGoogle([FromServices] IOptions<OptionsGoogle> options) =>
        new ConfigurationGoogle(string.IsNullOrWhiteSpace(options.Value.ClientId) ? null : options.Value.ClientId);

    /// <summary>Se connecter avec Google : échange le jeton d'identité Google contre un jeton Shwo.</summary>
    /// <remarks>
    /// Google ne crée jamais de compte : il ouvre un compte Shwo existant, retrouvé par son e-mail à la première
    /// connexion puis par le compte Google lié. Réservé pour l'instant aux directeurs et aux secrétaires,
    /// hors administrateur de la plateforme.
    /// </remarks>
    /// <response code="200">Compte trouvé et autorisé.</response>
    /// <response code="401">Jeton Google invalide, adresse non vérifiée, ou aucun compte Shwo actif correspondant.</response>
    /// <response code="403">Le compte existe, mais la connexion avec Google ne lui est pas ouverte.</response>
    [HttpPost("google")]
    [AllowAnonymous]
    [ProducesResponseType<Jeton>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Jeton>> ConnexionGoogle(
        ConnexionGoogleCommande commande,
        [FromServices] SeConnecterAvecGoogle seConnecter,
        CancellationToken ct)
    {
        Resultat<Jeton> resultat = await seConnecter.ExecuterAsync(commande, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Changer son propre mot de passe (tout compte connecté).</summary>
    /// <remarks>Les autres sessions sont coupées. La réponse contient un nouveau jeton, à utiliser à la place de l'ancien.</remarks>
    /// <response code="200">Le mot de passe est changé ; voici le nouveau jeton.</response>
    /// <response code="400">Ancien mot de passe incorrect, ou nouveau trop faible.</response>
    [HttpPost("mot-de-passe")]
    [ProducesResponseType<Jeton>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<Jeton>> ChangerMotDePasse(
        ChangerMotDePasseRequete requete,
        [FromServices] ChangerMonMotDePasse changer,
        CancellationToken ct)
    {
        Resultat<Jeton> resultat = await changer.ExecuterAsync(
            new ChangerMonMotDePasseCommande(Guid.Parse(User.FindFirst("sub")!.Value), requete.AncienMotDePasse, requete.NouveauMotDePasse),
            ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Corriger son prénom et son nom (personnel). La fiche du personnel suit.</summary>
    /// <remarks>La réponse contient un nouveau jeton, qui porte le nouveau nom. L'ancien reste valable.</remarks>
    /// <response code="200">Le nom est changé ; voici le nouveau jeton.</response>
    /// <response code="400">Prénom ou nom manquant, ou trop long.</response>
    /// <response code="403">Le nom d'un apprenant est celui de son dossier.</response>
    [HttpPut("moi")]
    [ProducesResponseType<Jeton>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<Jeton>> ChangerNom(ChangerNomRequete requete, [FromServices] ChangerMonNom changer, CancellationToken ct)
    {
        Resultat<Jeton> resultat = await changer.ExecuterAsync(
            new ChangerMonNomCommande(Guid.Parse(User.FindFirst("sub")!.Value), requete.Prenom, requete.Nom), ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Qui suis-je ? Utile au front pour afficher le nom, le rôle, le site, et l'onglet Centres pour l'administrateur.</summary>
    [HttpGet("moi")]
    [SansAbonnement]
    [ProducesResponseType<UtilisateurConnecte>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<UtilisateurConnecte> Moi()
    {
        string? site = User.FindFirst("site_id")?.Value;
        string? apprenant = User.FindFirst("apprenant_id")?.Value;
        string? centre = User.FindFirst(GenerateurJeton.RevendicationCentre)?.Value;

        // Le front s'en sert pour afficher, ou non, l'onglet Centres de l'administrateur de la plateforme.
        return new UtilisateurConnecte(
            Guid.Parse(User.FindFirst("sub")!.Value),
            User.FindFirst("email")!.Value,
            User.FindFirst("role")!.Value,
            site is null ? null : Guid.Parse(site),
            apprenant is null ? null : Guid.Parse(apprenant),
            centre is null ? null : Guid.Parse(centre),
            User.HasClaim(GenerateurJeton.RevendicationAdministrateurPlateforme, "true"),
            User.FindFirst(GenerateurJeton.RevendicationNom)?.Value,
            User.FindFirst(GenerateurJeton.RevendicationPrenom)?.Value);
    }

    /// <summary>
    /// À l'ouverture de la page « Créer mon mot de passe » : le lien est-il encore valable, et pour quelle adresse ?
    /// </summary>
    /// <remarks>Le jeton passe dans le corps de la requête, pas dans l'URL : il ne finit pas dans les journaux.</remarks>
    /// <response code="200">Le lien est valable.</response>
    /// <response code="400">Lien inconnu, expiré ou déjà utilisé.</response>
    [HttpPost("invitation/verification")]
    [AllowAnonymous]
    [ProducesResponseType<InvitationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<InvitationDto>> VerifierInvitation(
        VerifierInvitationRequete requete,
        [FromServices] VerifierInvitation verifier,
        CancellationToken ct)
    {
        Resultat<InvitationDto> resultat = await verifier.ExecuterAsync(requete.Jeton, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>
    /// La personne invitée donne son prénom et son nom, et choisit son mot de passe. Elle se connecte ensuite normalement.
    /// </summary>
    /// <response code="204">Mot de passe enregistré.</response>
    /// <response code="400">Lien plus valable, prénom ou nom manquant, mots de passe différents, ou règles non respectées.</response>
    [HttpPost("invitation/acceptation")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AccepterInvitation(
        AccepterInvitationCommande commande,
        [FromServices] AccepterInvitation accepter,
        CancellationToken ct)
    {
        Resultat<bool> resultat = await accepter.ExecuterAsync(commande, ct);

        return resultat.EstSucces ? NoContent() : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Mot de passe oublié : envoie un lien de réinitialisation, si l'adresse est celle d'un compte.</summary>
    /// <remarks>
    /// La réponse est la même, et aussi rapide, que l'adresse existe ou non : l'e-mail part en arrière-plan.
    /// Le lien est valable une heure et ne sert qu'une fois.
    /// </remarks>
    /// <response code="202">Demande prise en compte, que l'adresse existe ou non.</response>
    /// <response code="400">Adresse absente.</response>
    [HttpPost("mot-de-passe-oublie")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public IActionResult MotDePasseOublie(MotDePasseOublieRequete requete, [FromServices] FileMotsDePasseOublies file)
    {
        // 254 caractères : la longueur maximale d'une adresse e-mail.
        if (string.IsNullOrWhiteSpace(requete.Email) || requete.Email.Length > 254)
        {
            return this.VersProbleme(Erreur.Invalide("Saisissez l'adresse e-mail de votre compte."));
        }

        file.Ajouter(requete.Email);
        return Accepted();
    }

    /// <summary>À l'ouverture du lien « mot de passe oublié » : est-il encore valable, et pour quelle adresse ?</summary>
    /// <response code="200">Le lien est valable.</response>
    /// <response code="400">Lien inconnu, expiré ou déjà utilisé.</response>
    [HttpPost("mot-de-passe-oublie/verification")]
    [AllowAnonymous]
    [ProducesResponseType<LienReinitialisationDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LienReinitialisationDto>> VerifierReinitialisation(
        VerifierReinitialisationRequete requete,
        [FromServices] VerifierReinitialisation verifier,
        CancellationToken ct)
    {
        Resultat<LienReinitialisationDto> resultat = await verifier.ExecuterAsync(requete.Jeton, ct);

        return resultat.EstSucces ? Ok(resultat.Valeur) : this.VersProbleme(resultat.Erreur!);
    }

    /// <summary>Choisir un nouveau mot de passe depuis le lien reçu. Les sessions déjà ouvertes sont coupées.</summary>
    /// <response code="204">Mot de passe enregistré.</response>
    /// <response code="400">Lien plus valable, mots de passe différents, ou règles non respectées.</response>
    [HttpPost("mot-de-passe-oublie/reinitialisation")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReinitialiserParLien(
        ReinitialiserParLienCommande commande,
        [FromServices] ReinitialiserParLien reinitialiser,
        CancellationToken ct)
    {
        Resultat<bool> resultat = await reinitialiser.ExecuterAsync(commande, ct);

        return resultat.EstSucces ? NoContent() : this.VersProbleme(resultat.Erreur!);
    }
}
