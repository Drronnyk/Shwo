using Shwo.Application.Abstractions;
using Shwo.Application.Common;

namespace Shwo.Application.Tests.Fakes;

public sealed class FauxServiceIdentite : IServiceIdentite
{
    public sealed record Compte(Guid Id, string Email, string MotDePasse, string Role, Guid? SiteId)
    {
        public bool Actif { get; set; } = true;

        public Guid? ApprenantId { get; init; }

        public Guid? CentreId { get; init; }

        public bool EstAdministrateurPlateforme { get; init; }

        /// <summary>Pour un compte du personnel invité depuis sa fiche : ce membre.</summary>
        public Guid? MembrePersonnelId { get; init; }

        public string Email { get; set; } = Email;

        public string? JetonInvitation { get; set; }

        public DateTimeOffset? InvitationEnvoyeeLe { get; set; }

        public DateTimeOffset? InvitationExpireLe { get; set; }

        public string? JetonReinitialisation { get; set; }

        public DateTimeOffset? ReinitialisationDemandeeLe { get; set; }

        public DateTimeOffset? ReinitialisationExpireLe { get; set; }

        /// <summary>L'identifiant du compte Google lié, après une première connexion avec Google.</summary>
        public string? GoogleSujet { get; set; }

        public string MotDePasse { get; set; } = MotDePasse;

        public string? Nom { get; set; }

        public string Role { get; set; } = Role;

        public Guid? SiteId { get; set; } = SiteId;

        /// <summary>Change à chaque modification des droits, comme le SecurityStamp d'Identity.</summary>
        public string Tampon { get; set; } = Guid.NewGuid().ToString();

        public void Renouveler() => Tampon = Guid.NewGuid().ToString();

        public CompteDto VersDto() => new(
            Id, Email, Role, SiteId, Actif, ApprenantId, MembrePersonnelId, MotDePasse.Length > 0, InvitationExpireLe);

        public IdentiteVerifiee VersIdentite() => new(new UtilisateurConnecte(Id, Email, Role, SiteId, ApprenantId, CentreId, EstAdministrateurPlateforme, Nom), Tampon);
    }

    public List<Compte> Comptes { get; } = [];

    private Compte? Trouver(Guid id) => Comptes.SingleOrDefault(c => c.Id == id);

    /// <summary>Le nom de chaque centre, posé à la main quand un test le regarde.</summary>
    public Dictionary<Guid, string> NomsDesCentres { get; } = [];

    private string NomDuCentre(Compte compte) => NomsDesCentres.GetValueOrDefault(compte.CentreId ?? Guid.Empty, "Centre de test");

    private Task<IReadOnlyList<AccesCentre>> Acces(Func<Compte, bool> filtre, Guid? centreId) =>
        Task.FromResult<IReadOnlyList<AccesCentre>>([.. Comptes
            .Where(c => c.Actif && (centreId is null || c.CentreId == centreId) && filtre(c))
            .Select(c => new AccesCentre(c.VersIdentite(), NomDuCentre(c)))]);

    public Task<IReadOnlyList<AccesCentre>> VerifierAsync(string email, string motDePasse, Guid? centreId, CancellationToken ct) =>
        Acces(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase) && c.MotDePasse == motDePasse, centreId);

    /// <summary>Le seul compte que cet e-mail et ce mot de passe ouvrent ; null si aucun.</summary>
    public async Task<IdentiteVerifiee?> VerifierAsync(string email, string motDePasse, CancellationToken ct) =>
        (await VerifierAsync(email, motDePasse, null, ct)).SingleOrDefault()?.Identite;

    public Task<Resultat<Guid>> CreerAsync(string email, string motDePasse, string role, Guid? siteId, CancellationToken ct)
    {
        Compte compte = new(Guid.NewGuid(), email, motDePasse, role, siteId);
        Comptes.Add(compte);
        return Task.FromResult(Resultat<Guid>.Succes(compte.Id));
    }

    /// <summary>Simule un refus d'Identity à la création, pour vérifier que rien ne reste.</summary>
    public bool RefuserLaCreation { get; set; }

    public Task<Resultat<Guid>> CreerDirecteurInviteAsync(string email, Guid centreId, CancellationToken ct)
    {
        if (RefuserLaCreation)
        {
            return Task.FromResult<Resultat<Guid>>(Erreur.Invalide("Compte refusé."));
        }

        Compte compte = new(Guid.NewGuid(), email, string.Empty, Securite.Roles.Directeur, null) { CentreId = centreId };
        Comptes.Add(compte);
        return Task.FromResult(Resultat<Guid>.Succes(compte.Id));
    }

    public Task<DirecteurInvite?> TrouverDirecteurInviteAsync(Guid centreId, CancellationToken ct) =>
        Task.FromResult(Comptes
            .Where(c => c.CentreId == centreId && c.MotDePasse.Length == 0 && c.MembrePersonnelId is null)
            .Select(c => new DirecteurInvite(c.Id, c.Email))
            .FirstOrDefault());

    public Task<Resultat<Guid>> CreerCompteApprenantAsync(string email, string motDePasse, Guid apprenantId, Guid siteId, CancellationToken ct)
    {
        Compte compte = new(Guid.NewGuid(), email, motDePasse, Securite.Roles.Apprenant, siteId) { ApprenantId = apprenantId };
        Comptes.Add(compte);
        return Task.FromResult(Resultat<Guid>.Succes(compte.Id));
    }

    public Task<bool> CompteApprenantExisteAsync(Guid apprenantId, CancellationToken ct) =>
        Task.FromResult(Comptes.Any(c => c.ApprenantId == apprenantId));

    public Task<IReadOnlyList<CompteDto>> ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CompteDto>>(Comptes.OrderBy(c => c.Email).Select(c => c.VersDto()).ToList());

    public Task<CompteDto?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Trouver(id)?.VersDto());

    public Task DefinirActifAsync(Guid id, bool actif, CancellationToken ct)
    {
        Compte compte = Trouver(id)!;
        compte.Actif = actif;
        compte.Renouveler();
        return Task.CompletedTask;
    }

    public Task ChangerRoleAsync(Guid id, string role, Guid? siteId, CancellationToken ct)
    {
        Compte compte = Trouver(id)!;
        compte.Role = role;
        compte.SiteId = siteId;
        compte.Renouveler();
        return Task.CompletedTask;
    }

    /// <summary>Règle simplifiée des tests : 10 caractères minimum.</summary>
    private static Erreur? Faible(string motDePasse) =>
        motDePasse.Length < 10 ? Erreur.Invalide("Le mot de passe doit contenir au moins 10 caractères.") : null;

    public Task<Resultat<bool>> ReinitialiserMotDePasseAsync(Guid id, string nouveauMotDePasse, CancellationToken ct)
    {
        if (Faible(nouveauMotDePasse) is Erreur erreur)
        {
            return Task.FromResult<Resultat<bool>>(erreur);
        }

        Compte compte = Trouver(id)!;
        compte.MotDePasse = nouveauMotDePasse;
        compte.Renouveler();
        return Task.FromResult(Resultat<bool>.Succes(true));
    }

    public Task<Resultat<IdentiteVerifiee>> ChangerMotDePasseAsync(
        Guid id, string ancienMotDePasse, string nouveauMotDePasse, CancellationToken ct)
    {
        Compte? compte = Trouver(id);
        if (compte is null || compte.MotDePasse != ancienMotDePasse)
        {
            return Task.FromResult<Resultat<IdentiteVerifiee>>(Erreur.Invalide("Le mot de passe actuel est incorrect."));
        }

        if (Faible(nouveauMotDePasse) is Erreur erreur)
        {
            return Task.FromResult<Resultat<IdentiteVerifiee>>(erreur);
        }

        compte.MotDePasse = nouveauMotDePasse;
        compte.Renouveler();
        return Task.FromResult(Resultat<IdentiteVerifiee>.Succes(compte.VersIdentite()));
    }

    public Task<bool> JetonEncoreValideAsync(Guid id, string tampon, CancellationToken ct) =>
        Task.FromResult(Trouver(id) is { Actif: true } compte && compte.Tampon == tampon);

    public Task<IReadOnlyList<AccesCentre>> TrouverPourGoogleAsync(string sujetGoogle, string email, Guid? centreId, CancellationToken ct) =>
        Acces(
            c => c.GoogleSujet == sujetGoogle
                || (c.GoogleSujet is null && string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)
                    && !Comptes.Any(lie => lie.CentreId == c.CentreId && lie.GoogleSujet == sujetGoogle)),
            centreId);

    public Task LierGoogleAsync(Guid id, string sujetGoogle, CancellationToken ct)
    {
        Compte compte = Trouver(id)!;
        compte.GoogleSujet ??= sujetGoogle;
        return Task.CompletedTask;
    }

    /// <summary>Le centre où les comptes invités sont créés, comme le centre courant du vrai service.</summary>
    public Guid? CentreCourant { get; set; }

    /// <summary>L'heure à laquelle les jetons d'invitation sont comparés.</summary>
    public DateTimeOffset Maintenant { get; set; } = DateTimeOffset.UtcNow;

    public Task<CompteMembre?> TrouverCompteDuMembreAsync(Guid membreId, string? emailFiche, CancellationToken ct)
    {
        Compte? compte = Comptes.SingleOrDefault(c => c.MembrePersonnelId == membreId)
            ?? Comptes.SingleOrDefault(c => c.MembrePersonnelId is null && c.ApprenantId is null && emailFiche is not null
                && string.Equals(c.Email, emailFiche, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(compte is null
            ? null
            : new CompteMembre(compte.Id, compte.Email, compte.MotDePasse.Length > 0, compte.Actif, compte.InvitationEnvoyeeLe, compte.InvitationExpireLe));
    }

    public Task<Resultat<Guid>> CreerCompteInviteAsync(string email, string role, Guid? siteId, Guid membreId, CancellationToken ct)
    {
        if (Comptes.Any(c => c.CentreId == CentreCourant && string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)))
        {
            return Task.FromResult<Resultat<Guid>>(Erreur.Invalide($"L'adresse {email} est déjà prise."));
        }

        Compte compte = new(Guid.NewGuid(), email, string.Empty, role, siteId) { MembrePersonnelId = membreId, CentreId = CentreCourant };
        Comptes.Add(compte);
        return Task.FromResult(Resultat<Guid>.Succes(compte.Id));
    }

    public Task<Resultat<bool>> ChangerEmailAsync(Guid id, string email, CancellationToken ct)
    {
        Trouver(id)!.Email = email;
        return Task.FromResult(Resultat<bool>.Succes(true));
    }

    public Task<string> PreparerInvitationAsync(Guid id, DateTimeOffset envoyeeLe, DateTimeOffset expireLe, CancellationToken ct)
    {
        Compte compte = Trouver(id)!;
        compte.JetonInvitation = Guid.NewGuid().ToString("N");
        compte.InvitationEnvoyeeLe = envoyeeLe;
        compte.InvitationExpireLe = expireLe;
        return Task.FromResult(compte.JetonInvitation);
    }

    private Compte? CompteInvite(string jeton) =>
        Comptes.SingleOrDefault(c => c.JetonInvitation == jeton && c.InvitationExpireLe > Maintenant && c.Actif);

    public Task<InvitationEnAttente?> TrouverInvitationAsync(string jeton, CancellationToken ct) =>
        Task.FromResult(CompteInvite(jeton) is Compte c ? new InvitationEnAttente(c.Email, c.MembrePersonnelId is null) : null);

    public Task<Resultat<bool>> AccepterInvitationAsync(string jeton, string motDePasse, string? nom, CancellationToken ct)
    {
        Compte? compte = CompteInvite(jeton);
        if (compte is null)
        {
            return Task.FromResult<Resultat<bool>>(Erreur.Invalide("Ce lien d'invitation n'est plus valable."));
        }

        if (Faible(motDePasse) is Erreur erreur)
        {
            return Task.FromResult<Resultat<bool>>(erreur);
        }

        compte.MotDePasse = motDePasse;
        compte.Nom = nom;
        compte.JetonInvitation = null;
        compte.InvitationExpireLe = null;
        compte.Renouveler();
        return Task.FromResult(Resultat<bool>.Succes(true));
    }

    public Task<IReadOnlyList<DemandeReinitialisation>> PreparerReinitialisationAsync(
        string email, DateTimeOffset demandeeLe, DateTimeOffset expireLe, DateTimeOffset dernierEnvoiAvant, CancellationToken ct)
    {
        List<DemandeReinitialisation> demandes = [];
        foreach (Compte compte in Comptes.Where(c => string.Equals(c.Email, email, StringComparison.OrdinalIgnoreCase)
            && c is { Actif: true, MotDePasse.Length: > 0 } && !(c.ReinitialisationDemandeeLe > dernierEnvoiAvant)))
        {
            compte.JetonReinitialisation = Guid.NewGuid().ToString("N");
            compte.ReinitialisationDemandeeLe = demandeeLe;
            compte.ReinitialisationExpireLe = expireLe;
            demandes.Add(new DemandeReinitialisation(compte.Email, compte.JetonReinitialisation, NomDuCentre(compte)));
        }

        return Task.FromResult<IReadOnlyList<DemandeReinitialisation>>(demandes);
    }

    private Compte? CompteAReinitialiser(string jeton) =>
        Comptes.SingleOrDefault(c => c.JetonReinitialisation == jeton && c.ReinitialisationExpireLe > Maintenant && c.Actif);

    public Task<string?> EmailReinitialisationAsync(string jeton, CancellationToken ct) =>
        Task.FromResult(CompteAReinitialiser(jeton)?.Email);

    public async Task<Resultat<string>> ReinitialiserParLienAsync(string jeton, string motDePasse, CancellationToken ct)
    {
        Compte? compte = CompteAReinitialiser(jeton);
        if (compte is null)
        {
            return Securite.ReinitialiserParLien.LienInvalide;
        }

        Resultat<bool> resultat = await ReinitialiserMotDePasseAsync(compte.Id, motDePasse, ct);
        if (!resultat.EstSucces)
        {
            return resultat.Erreur!;
        }

        compte.JetonReinitialisation = null;
        return Resultat<string>.Succes(compte.Email);
    }
}

/// <summary>Garde les e-mails au lieu de les envoyer ; peut aussi simuler une panne du fournisseur.</summary>
public sealed class FauxEnvoyeurEmail : IEnvoyeurEmail
{
    public List<MessageEmail> Envoyes { get; } = [];

    public bool EnPanne { get; set; }

    public Task<bool> EnvoyerAsync(MessageEmail message, CancellationToken ct)
    {
        if (EnPanne)
        {
            return Task.FromResult(false);
        }

        Envoyes.Add(message);
        return Task.FromResult(true);
    }
}

public sealed class FauxLiensFront : ILiensFront
{
    public string CreerMotDePasse(string jeton) => $"https://shwo.test/creer-mot-de-passe?jeton={jeton}";

    public string ReinitialiserMotDePasse(string jeton) => $"https://shwo.test/reinitialiser-mot-de-passe?jeton={jeton}";
}

/// <summary>Google simulé : seuls les jetons ajoutés sont reconnus, comme s'ils étaient bien signés.</summary>
public sealed class FauxVerificateurGoogle : IVerificateurGoogle
{
    private readonly Dictionary<string, IdentiteGoogle> _jetons = [];

    public void Ajouter(string jeton, IdentiteGoogle identite) => _jetons[jeton] = identite;

    public Task<IdentiteGoogle?> VerifierAsync(string jetonGoogle, CancellationToken ct) =>
        Task.FromResult(_jetons.GetValueOrDefault(jetonGoogle));
}

public sealed class FauxGenerateurJeton : IGenerateurJeton
{
    public Jeton Generer(IdentiteVerifiee identite) =>
        new($"jeton-de-{identite.Utilisateur.Email}-{identite.Utilisateur.Role}", DateTimeOffset.MaxValue);
}
