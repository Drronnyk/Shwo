using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Securite;
using Shwo.Domain.Centres;
using Shwo.Infrastructure.Persistance;

namespace Shwo.Infrastructure.Identite;

/// <remarks>
/// La révocation des jetons repose sur le SecurityStamp d'Identity : une valeur aléatoire, renouvelée
/// à chaque changement de droits. Le jeton la contient ; l'API la compare à chaque requête.
/// Les comptes ne sont pas filtrés par centre dans la base : la connexion doit retrouver un e-mail
/// quel que soit son centre, et peut en trouver un par centre. La liste et la fiche d'un compte, elles, s'arrêtent au centre courant.
/// Un centre suspendu ferme la porte à tous ses comptes : connexion refusée, jetons déjà émis refusés.
/// </remarks>
internal sealed class ServiceIdentite(
    UserManager<Utilisateur> utilisateurs,
    RoleManager<IdentityRole<Guid>> roles,
    ShwoDbContext db,
    TimeProvider horloge,
    ICentreCourant? centreCourant = null) : IServiceIdentite
{
    /// <summary>Le nom du centre créé avec le premier directeur, s'il n'est pas donné dans la configuration.</summary>
    public const string NomCentreParDefaut = "Mon centre de langues";

    public async Task<IReadOnlyList<AccesCentre>> VerifierAsync(string email, string motDePasse, Guid? centreId, CancellationToken ct)
    {
        // Un centre suspendu ou un compte désactivé : même réponse qu'un mauvais mot de passe, sans compter d'échec.
        string? normalise = utilisateurs.NormalizeEmail(email);
        List<CompteOuvert> comptes = await ComptesOuvertsAsync(
            u => u.NormalizedEmail == normalise && (centreId == null || u.CentreId == centreId), ct);

        List<CompteOuvert> ouverts = [];
        List<CompteOuvert> refuses = [];
        foreach (CompteOuvert compte in comptes)
        {
            (await utilisateurs.CheckPasswordAsync(compte.Utilisateur, motDePasse) ? ouverts : refuses).Add(compte);
        }

        if (ouverts.Count == 0)
        {
            await CompterUnEchecAsync(refuses);
            return [];
        }

        // Un directeur peut donner le mot de passe de son choix à un compte de son centre. S'il essayait ainsi, l'un après
        // l'autre, des mots de passe sur l'adresse de quelqu'un, le choix du centre lui dirait lequel est bon ailleurs.
        // La première connexion après chaque changement compte donc comme un essai raté sur les autres comptes de l'adresse,
        // et les suivantes non : qui a deux mots de passe différents ne bloque pas son autre compte en travaillant.
        if (refuses.Count > 0 && ouverts.Any(c => c.Utilisateur.TamponDerniereConnexion != c.Utilisateur.SecurityStamp))
        {
            await CompterUnEchecAsync(refuses);
            foreach (CompteOuvert compte in ouverts)
            {
                compte.Utilisateur.TamponDerniereConnexion = compte.Utilisateur.SecurityStamp;
                await utilisateurs.UpdateAsync(compte.Utilisateur);
            }
        }

        foreach (CompteOuvert compte in ouverts)
        {
            await utilisateurs.ResetAccessFailedCountAsync(compte.Utilisateur);
        }

        return await AccesAsync(ouverts);
    }

    /// <summary>Au 5e échec, Identity bloque le compte pendant 15 minutes.</summary>
    private async Task CompterUnEchecAsync(List<CompteOuvert> comptes)
    {
        foreach (CompteOuvert compte in comptes)
        {
            await utilisateurs.AccessFailedAsync(compte.Utilisateur);
        }
    }

    public async Task<IReadOnlyList<AccesCentre>> TrouverPourGoogleAsync(string sujetGoogle, string email, Guid? centreId, CancellationToken ct)
    {
        // Dans chaque centre : le compte déjà lié ; s'il n'y en a pas, celui de cet e-mail qui n'est lié à aucun autre.
        string? normalise = utilisateurs.NormalizeEmail(email);
        return await AccesAsync(await ComptesOuvertsAsync(
            u => (centreId == null || u.CentreId == centreId)
                && (u.GoogleSujet == sujetGoogle
                    || (u.GoogleSujet == null && u.NormalizedEmail == normalise
                        && !db.Users.Any(lie => lie.CentreId == u.CentreId && lie.GoogleSujet == sujetGoogle))),
            ct));
    }

    private sealed record CompteOuvert(Utilisateur Utilisateur, string NomCentre);

    /// <summary>Parmi ces comptes, ceux qui peuvent se connecter : actifs, pas bloqués, dans un centre actif.</summary>
    private async Task<List<CompteOuvert>> ComptesOuvertsAsync(Expression<Func<Utilisateur, bool>> filtre, CancellationToken ct)
    {
        var lignes = await utilisateurs.Users
            .Where(filtre)
            .Where(u => u.Actif)
            .Join(db.Centres.Where(c => c.Actif), u => u.CentreId, c => c.Id, (u, c) => new { Utilisateur = u, c.Nom })
            .ToListAsync(ct);

        List<CompteOuvert> comptes = [];
        foreach (var ligne in lignes)
        {
            if (!await utilisateurs.IsLockedOutAsync(ligne.Utilisateur))
            {
                comptes.Add(new CompteOuvert(ligne.Utilisateur, ligne.Nom));
            }
        }

        return comptes;
    }

    private async Task<IReadOnlyList<AccesCentre>> AccesAsync(List<CompteOuvert> comptes)
    {
        List<AccesCentre> acces = [];
        foreach (CompteOuvert compte in comptes)
        {
            acces.Add(new AccesCentre(await IdentiteAsync(compte.Utilisateur), compte.NomCentre));
        }

        return acces;
    }

    public async Task LierGoogleAsync(Guid id, string sujetGoogle, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);
        if (utilisateur.GoogleSujet is null)
        {
            utilisateur.GoogleSujet = sujetGoogle;
            IdentityResult resultat = await utilisateurs.UpdateAsync(utilisateur);
            if (!resultat.Succeeded)
            {
                throw new InvalidOperationException($"Impossible de lier le compte Google : {Messages(resultat)}");
            }
        }
    }

    public Task<Resultat<Guid>> CreerAsync(string email, string motDePasse, string role, Guid? siteId, CancellationToken ct) =>
        CreerAvecRoleAsync(email, motDePasse, role, siteId, apprenantId: null, CentreObligatoire());

    /// <summary>Le premier directeur d'un centre ouvert par l'administrateur : il rejoint ce centre-là, sans mot de passe.</summary>
    public Task<Resultat<Guid>> CreerDirecteurInviteAsync(string email, Guid centreId, CancellationToken ct) =>
        CreerInviteAsync(
            new Utilisateur { Id = Guid.CreateVersion7(), Email = email, CentreId = centreId },
            Application.Securite.Roles.Directeur);

    public Task<DirecteurInvite?> TrouverDirecteurInviteAsync(Guid centreId, CancellationToken ct) =>
        DirecteursInvites(utilisateurs.Users)
            .Where(u => u.CentreId == centreId)
            .Select(u => new DirecteurInvite(u.Id, u.Email!))
            .FirstOrDefaultAsync(ct);

    /// <summary>
    /// Les premiers directeurs qui n'ont pas encore activé leur compte : invités sans fiche (le personnel en a une),
    /// sans mot de passe, et jamais entrés avec Google non plus.
    /// </summary>
    internal static IQueryable<Utilisateur> DirecteursInvites(IQueryable<Utilisateur> comptes) =>
        comptes.Where(u => u.PasswordHash == null && u.GoogleSujet == null && u.Actif
            && u.MembrePersonnelId == null && u.ApprenantId == null);

    public Task<Resultat<Guid>> CreerCompteApprenantAsync(string email, string motDePasse, Guid apprenantId, Guid siteId, CancellationToken ct) =>
        CreerAvecRoleAsync(email, motDePasse, Application.Securite.Roles.Apprenant, siteId, apprenantId, CentreObligatoire());

    /// <summary>Un nouveau compte rejoint le centre de la personne qui le crée.</summary>
    private Guid CentreObligatoire() =>
        centreCourant?.CentreId
        ?? throw new InvalidOperationException("Impossible de créer un compte : aucun centre de langues n'est connu pour cette requête.");

    public async Task<bool> CompteApprenantExisteAsync(Guid apprenantId, CancellationToken ct) =>
        await utilisateurs.Users.AnyAsync(u => u.ApprenantId == apprenantId, ct);

    private async Task<Resultat<Guid>> CreerAvecRoleAsync(
        string email, string motDePasse, string role, Guid? siteId, Guid? apprenantId, Guid centreId,
        bool estAdministrateurPlateforme = false)
    {
        await CreerRoleSiBesoinAsync(role);

        Utilisateur utilisateur = new()
        {
            Id = Guid.CreateVersion7(), Email = email, SiteId = siteId, ApprenantId = apprenantId,
            CentreId = centreId, EstAdministrateurPlateforme = estAdministrateurPlateforme,
        };

        utilisateur.UserName = utilisateur.Id.ToString();
        IdentityResult creation = await utilisateurs.CreateAsync(utilisateur, motDePasse ?? string.Empty);
        if (!creation.Succeeded)
        {
            return Erreur.Invalide(Messages(creation));
        }

        await utilisateurs.AddToRoleAsync(utilisateur, role);
        return Resultat<Guid>.Succes(utilisateur.Id);
    }

    public async Task<IReadOnlyList<CompteDto>> ListerAsync(CancellationToken ct)
    {
        // Une requête pour les comptes, puis une par compte pour son rôle : le personnel d'un centre
        // compte quelques dizaines de personnes, la simplicité l'emporte sur une jointure à la main.
        List<Utilisateur> lignes = await ComptesDuCentre().AsNoTracking().OrderBy(u => u.Email).ToListAsync(ct);

        List<CompteDto> comptes = [];
        foreach (Utilisateur utilisateur in lignes)
        {
            comptes.Add(await VersDtoAsync(utilisateur));
        }

        return comptes;
    }

    public async Task<CompteDto?> TrouverAsync(Guid id, CancellationToken ct)
    {
        // Un compte d'un autre centre est traité comme inexistant : les modifications passent toutes par ici.
        Utilisateur? utilisateur = await ComptesDuCentre().SingleOrDefaultAsync(u => u.Id == id, ct);
        return utilisateur is null ? null : await VersDtoAsync(utilisateur);
    }

    /// <summary>Les comptes du centre courant, ou tous quand aucun centre n'est connu.</summary>
    private IQueryable<Utilisateur> ComptesDuCentre() =>
        centreCourant?.CentreId is Guid centreId
            ? utilisateurs.Users.Where(u => u.CentreId == centreId)
            : utilisateurs.Users;

    public async Task DefinirActifAsync(Guid id, bool actif, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);
        utilisateur.Actif = actif;
        await utilisateurs.UpdateAsync(utilisateur);
        await utilisateurs.UpdateSecurityStampAsync(utilisateur);
    }

    public async Task ChangerRoleAsync(Guid id, string role, Guid? siteId, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);
        await CreerRoleSiBesoinAsync(role);

        IList<string> anciens = await utilisateurs.GetRolesAsync(utilisateur);
        await utilisateurs.RemoveFromRolesAsync(utilisateur, anciens);
        await utilisateurs.AddToRoleAsync(utilisateur, role);

        utilisateur.SiteId = siteId;
        await utilisateurs.UpdateAsync(utilisateur);
        await utilisateurs.UpdateSecurityStampAsync(utilisateur);
    }

    public async Task<Resultat<bool>> ReinitialiserMotDePasseAsync(Guid id, string nouveauMotDePasse, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);

        // On vérifie d'abord les règles (longueur, majuscule…), puis on remplace le hachage.
        // Le jeton de réinitialisation d'Identity est fait pour un lien envoyé par e-mail : inutile ici,
        // le directeur est déjà authentifié.
        List<IdentityError> erreurs = [];
        foreach (IPasswordValidator<Utilisateur> validateur in utilisateurs.PasswordValidators)
        {
            IdentityResult verification = await validateur.ValidateAsync(utilisateurs, utilisateur, nouveauMotDePasse);
            erreurs.AddRange(verification.Errors);
        }

        if (erreurs.Count > 0)
        {
            return Erreur.Invalide(Messages(IdentityResult.Failed([.. erreurs])));
        }

        utilisateur.PasswordHash = utilisateurs.PasswordHasher.HashPassword(utilisateur, nouveauMotDePasse);
        EteindreReinitialisation(utilisateur);
        await utilisateurs.UpdateSecurityStampAsync(utilisateur); // enregistre aussi le hachage

        // Un compte bloqué après 5 échecs est débloqué : c'est souvent pour ça qu'on appelle le directeur.
        await utilisateurs.SetLockoutEndDateAsync(utilisateur, null);
        await utilisateurs.ResetAccessFailedCountAsync(utilisateur);
        return Resultat<bool>.Succes(true);
    }

    public async Task<Resultat<IdentiteVerifiee>> ChangerMotDePasseAsync(
        Guid id, string ancienMotDePasse, string nouveauMotDePasse, CancellationToken ct)
    {
        Utilisateur? utilisateur = await utilisateurs.FindByIdAsync(id.ToString());
        if (utilisateur is null || !utilisateur.Actif)
        {
            return Erreur.NonAutorise("Compte introuvable ou désactivé.");
        }

        if (!await utilisateurs.CheckPasswordAsync(utilisateur, ancienMotDePasse))
        {
            return Erreur.Invalide("Le mot de passe actuel est incorrect.");
        }

        EteindreReinitialisation(utilisateur); // enregistré avec le nouveau mot de passe

        // ChangePasswordAsync renouvelle aussi le SecurityStamp : les autres sessions sont coupées.
        IdentityResult resultat = await utilisateurs.ChangePasswordAsync(utilisateur, ancienMotDePasse, nouveauMotDePasse);
        if (!resultat.Succeeded)
        {
            return Erreur.Invalide(Messages(resultat));
        }

        return Resultat<IdentiteVerifiee>.Succes(await IdentiteAsync(utilisateur));
    }

    public async Task<bool> JetonEncoreValideAsync(Guid id, string tampon, CancellationToken ct)
    {
        // Lecture légère, sans charger le compte entier : appelée à chaque requête authentifiée.
        // Le centre doit être actif : une suspension coupe aussi les sessions déjà ouvertes.
        return await utilisateurs.Users
            .AnyAsync(u => u.Id == id && u.Actif && u.SecurityStamp == tampon
                && db.Centres.Any(c => c.Id == u.CentreId && c.Actif), ct);
    }

    /// <summary>
    /// Au tout premier démarrage, la base n'a aucun compte : personne ne pourrait se connecter.
    /// On crée alors le premier centre et son directeur, décrits dans la configuration (jamais dans Git).
    /// Ce directeur administre aussi la plateforme : sans lui, personne ne pourrait ouvrir d'autres centres.
    /// </summary>
    public async Task<bool> CreerPremierDirecteurSiBesoinAsync(
        string? email, string? motDePasse, CancellationToken ct, string? nomCentre = null)
    {
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(motDePasse) || await utilisateurs.Users.AnyAsync(ct))
        {
            return false;
        }

        Centre centre = Centre.Creer(string.IsNullOrWhiteSpace(nomCentre) ? NomCentreParDefaut : nomCentre, horloge.GetUtcNow());
        db.Centres.Add(centre);
        await db.SaveChangesAsync(ct);

        Resultat<Guid> resultat = await CreerAvecRoleAsync(
            email.Trim(), motDePasse, Application.Securite.Roles.Directeur, siteId: null, apprenantId: null, centre.Id,
            estAdministrateurPlateforme: true);
        return resultat.EstSucces
            ? true
            : throw new InvalidOperationException($"Impossible de créer le premier directeur : {resultat.Erreur!.Message}");
    }

    public async Task<CompteMembre?> TrouverCompteDuMembreAsync(Guid membreId, string? emailFiche, CancellationToken ct)
    {
        Utilisateur? utilisateur = await ComptesDuCentre().SingleOrDefaultAsync(u => u.MembrePersonnelId == membreId, ct);
        if (utilisateur is null && !string.IsNullOrWhiteSpace(emailFiche))
        {
            // Un compte du personnel créé avant le lien fiche-compte : même adresse, même centre, pas d'apprenant.
            string normalise = utilisateurs.NormalizeEmail(emailFiche)!;
            utilisateur = await ComptesDuCentre().SingleOrDefaultAsync(
                u => u.NormalizedEmail == normalise && u.MembrePersonnelId == null && u.ApprenantId == null, ct);
        }

        return utilisateur is null
            ? null
            : new CompteMembre(
                utilisateur.Id, utilisateur.Email!, utilisateur.PasswordHash is not null, utilisateur.Actif,
                utilisateur.InvitationEnvoyeeLe, utilisateur.InvitationExpireLe);
    }

    public Task<Resultat<Guid>> CreerCompteInviteAsync(string email, string role, Guid? siteId, Guid membreId, CancellationToken ct) =>
        CreerInviteAsync(
            new Utilisateur
            {
                Id = Guid.CreateVersion7(), Email = email, SiteId = siteId, CentreId = CentreObligatoire(),
                MembrePersonnelId = membreId,
            },
            role);

    private async Task<Resultat<Guid>> CreerInviteAsync(Utilisateur utilisateur, string role)
    {
        await CreerRoleSiBesoinAsync(role);

        // Sans mot de passe : CheckPasswordAsync refuse toute connexion tant que l'invitation n'est pas acceptée.
        utilisateur.UserName = utilisateur.Id.ToString();
        IdentityResult creation = await utilisateurs.CreateAsync(utilisateur);
        if (!creation.Succeeded)
        {
            return Erreur.Invalide(Messages(creation));
        }

        await utilisateurs.AddToRoleAsync(utilisateur, role);
        return Resultat<Guid>.Succes(utilisateur.Id);
    }

    public async Task<Resultat<bool>> ChangerEmailAsync(Guid id, string email, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);
        utilisateur.Email = email;
        EteindreReinitialisation(utilisateur); // un lien déjà parti à l'ancienne adresse ne vaut plus rien
        IdentityResult resultat = await utilisateurs.UpdateAsync(utilisateur);
        return resultat.Succeeded ? Resultat<bool>.Succes(true) : Erreur.Invalide(Messages(resultat));
    }

    public async Task<string> PreparerInvitationAsync(Guid id, DateTimeOffset envoyeeLe, DateTimeOffset expireLe, CancellationToken ct)
    {
        Utilisateur utilisateur = await TrouverOuEchouerAsync(id);

        string jeton = NouveauJeton();
        utilisateur.InvitationEmpreinte = Empreinte(jeton);
        utilisateur.InvitationEnvoyeeLe = envoyeeLe;
        utilisateur.InvitationExpireLe = expireLe;
        await utilisateurs.UpdateAsync(utilisateur);
        return jeton;
    }

    public async Task<InvitationEnAttente?> TrouverInvitationAsync(string jeton, CancellationToken ct) =>
        await CompteInviteAsync(jeton, ct) is Utilisateur u ? new InvitationEnAttente(u.Email!, u.MembrePersonnelId is null) : null;

    public async Task<Resultat<bool>> AccepterInvitationAsync(string jeton, string motDePasse, string? nom, CancellationToken ct)
    {
        Utilisateur? utilisateur = await CompteInviteAsync(jeton, ct);
        if (utilisateur is null)
        {
            return Erreur.Invalide("Ce lien d'invitation n'est plus valable. Une nouvelle invitation est nécessaire pour activer le compte.");
        }

        // AddPasswordAsync vérifie les règles, pose le hachage et renouvelle le tampon de sécurité.
        IdentityResult resultat = await utilisateurs.AddPasswordAsync(utilisateur, motDePasse ?? string.Empty);
        if (!resultat.Succeeded)
        {
            return Erreur.Invalide(Messages(resultat));
        }

        // Le lien ne sert qu'une fois ; ouvrir l'e-mail prouve que l'adresse est bien à lui.
        utilisateur.InvitationEmpreinte = null;
        utilisateur.InvitationExpireLe = null;
        utilisateur.EmailConfirmed = true;
        utilisateur.Nom = nom;
        await utilisateurs.UpdateAsync(utilisateur);
        return Resultat<bool>.Succes(true);
    }

    /// <summary>
    /// Le compte invité qui porte ce jeton, encore sans mot de passe, actif et dans un centre actif. Cherché sans le
    /// filtre de centre : la personne qui ouvre le lien n'est pas connectée.
    /// </summary>
    private async Task<Utilisateur?> CompteInviteAsync(string jeton, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(jeton))
        {
            return null;
        }

        string empreinte = Empreinte(jeton);
        DateTimeOffset maintenant = horloge.GetUtcNow();
        return await utilisateurs.Users.SingleOrDefaultAsync(
            u => u.InvitationEmpreinte == empreinte && u.InvitationExpireLe > maintenant && u.Actif && u.PasswordHash == null
                && db.Centres.Any(c => c.Id == u.CentreId && c.Actif),
            ct);
    }

    public async Task<IReadOnlyList<DemandeReinitialisation>> PreparerReinitialisationAsync(
        string email, DateTimeOffset demandeeLe, DateTimeOffset expireLe, DateTimeOffset dernierEnvoiAvant, CancellationToken ct)
    {
        // Un compte bloqué après 5 échecs y a droit : c'est souvent là qu'on se rend compte de l'oubli.
        // Un compte invité sans mot de passe, non : c'est au directeur de renvoyer l'invitation.
        string? normalise = utilisateurs.NormalizeEmail(email);
        var comptes = await utilisateurs.Users
            .Where(u => u.NormalizedEmail == normalise && u.Actif && u.PasswordHash != null
                && (u.ReinitialisationDemandeeLe == null || u.ReinitialisationDemandeeLe <= dernierEnvoiAvant))
            .Join(db.Centres.Where(c => c.Actif), u => u.CentreId, c => c.Id, (u, c) => new { Utilisateur = u, c.Nom })
            .ToListAsync(ct);

        List<DemandeReinitialisation> demandes = [];
        foreach (var compte in comptes)
        {
            string jeton = NouveauJeton();
            compte.Utilisateur.ReinitialisationEmpreinte = Empreinte(jeton);
            compte.Utilisateur.ReinitialisationDemandeeLe = demandeeLe;
            compte.Utilisateur.ReinitialisationExpireLe = expireLe;
            IdentityResult resultat = await utilisateurs.UpdateAsync(compte.Utilisateur);
            if (!resultat.Succeeded)
            {
                throw new InvalidOperationException($"Impossible de préparer le lien de réinitialisation : {Messages(resultat)}");
            }

            demandes.Add(new DemandeReinitialisation(compte.Utilisateur.Email!, jeton, compte.Nom));
        }

        return demandes;
    }

    public async Task<string?> EmailReinitialisationAsync(string jeton, CancellationToken ct) =>
        (await CompteAReinitialiserAsync(jeton, ct))?.Email;

    public async Task<Resultat<string>> ReinitialiserParLienAsync(string jeton, string motDePasse, CancellationToken ct)
    {
        Utilisateur? utilisateur = await CompteAReinitialiserAsync(jeton, ct);
        if (utilisateur is null)
        {
            return ReinitialiserParLien.LienInvalide;
        }

        // Le même remplacement que celui du directeur : règles, sessions coupées, compte débloqué, lien éteint.
        Resultat<bool> resultat = await ReinitialiserMotDePasseAsync(utilisateur.Id, motDePasse, ct);
        return resultat.EstSucces ? Resultat<string>.Succes(utilisateur.Email!) : resultat.Erreur!;
    }

    /// <summary>Le compte qui porte ce jeton « mot de passe oublié », encore valable, actif et dans un centre actif.</summary>
    private async Task<Utilisateur?> CompteAReinitialiserAsync(string jeton, CancellationToken ct)
    {
        string empreinte = Empreinte(jeton);
        DateTimeOffset maintenant = horloge.GetUtcNow();
        return await utilisateurs.Users.SingleOrDefaultAsync(
            u => u.ReinitialisationEmpreinte == empreinte && u.ReinitialisationExpireLe > maintenant && u.Actif
                && db.Centres.Any(c => c.Id == u.CentreId && c.Actif),
            ct);
    }

    /// <summary>Le lien en cours ne vaut plus rien. L'appelant enregistre le compte.</summary>
    private static void EteindreReinitialisation(Utilisateur utilisateur)
    {
        utilisateur.ReinitialisationEmpreinte = null;
        utilisateur.ReinitialisationExpireLe = null;
    }

    /// <summary>32 octets aléatoires : impossible à deviner. En base64 « URL », pour passer tels quels dans un lien.</summary>
    private static string NouveauJeton() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string Empreinte(string jeton) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(jeton)));

    private async Task<Utilisateur> TrouverOuEchouerAsync(Guid id) =>
        await utilisateurs.FindByIdAsync(id.ToString())
        ?? throw new InvalidOperationException($"Le compte {id} n'existe pas : le cas d'usage aurait dû le vérifier.");

    private async Task CreerRoleSiBesoinAsync(string role)
    {
        if (!await roles.RoleExistsAsync(role))
        {
            await roles.CreateAsync(new IdentityRole<Guid>(role) { Id = Guid.CreateVersion7() });
        }
    }

    private async Task<IdentiteVerifiee> IdentiteAsync(Utilisateur utilisateur)
    {
        string role = (await utilisateurs.GetRolesAsync(utilisateur)).Single();
        string tampon = await utilisateurs.GetSecurityStampAsync(utilisateur);
        return new IdentiteVerifiee(
            new UtilisateurConnecte(
                utilisateur.Id, utilisateur.Email!, role, utilisateur.SiteId, utilisateur.ApprenantId, utilisateur.CentreId,
                utilisateur.EstAdministrateurPlateforme, utilisateur.Nom),
            tampon);
    }

    private async Task<CompteDto> VersDtoAsync(Utilisateur utilisateur)
    {
        string role = (await utilisateurs.GetRolesAsync(utilisateur)).SingleOrDefault() ?? string.Empty;
        return new CompteDto(utilisateur.Id, utilisateur.Email!, role, utilisateur.SiteId, utilisateur.Actif, utilisateur.ApprenantId,
            utilisateur.MembrePersonnelId, utilisateur.PasswordHash is not null, utilisateur.InvitationExpireLe);
    }

    private static string Messages(IdentityResult resultat) => string.Join(" ", resultat.Errors.Select(e => e.Description));
}
