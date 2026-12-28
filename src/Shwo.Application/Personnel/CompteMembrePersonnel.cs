using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Emails;
using Shwo.Application.Plateforme;
using Shwo.Application.Securite;
using Shwo.Domain.Centres;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Personnel;

/// <summary>Où en est le compte de connexion d'un membre du personnel.</summary>
public enum StatutCompteMembre
{
    /// <summary>Pas de compte : le directeur peut envoyer une invitation.</summary>
    Aucun,

    /// <summary>Invitation envoyée, lien encore valable : le membre n'a pas encore choisi son mot de passe.</summary>
    InvitationEnvoyee,

    /// <summary>Le lien a expiré sans être utilisé : le directeur peut renvoyer l'invitation.</summary>
    InvitationExpiree,

    /// <summary>Le membre a choisi son mot de passe : il se connecte.</summary>
    Actif,

    /// <summary>Le compte a été désactivé.</summary>
    Desactive,
}

/// <summary>L'onglet « Compte de connexion » de la fiche d'un membre.</summary>
/// <param name="Email">L'adresse du compte ; sans compte, celle de la fiche, proposée pour l'invitation.</param>
/// <param name="EmailEnvoye">Après une invitation seulement : faux si l'e-mail n'est pas parti (à renvoyer).</param>
public sealed record CompteMembreDto(
    StatutCompteMembre Statut,
    string? Email,
    DateTimeOffset? InvitationEnvoyeeLe,
    DateTimeOffset? InvitationExpireLe,
    bool? EmailEnvoye = null)
{
    internal static CompteMembreDto Depuis(CompteMembre? compte, string? emailFiche, DateTimeOffset maintenant)
    {
        if (compte is null)
        {
            return new CompteMembreDto(StatutCompteMembre.Aucun, emailFiche, null, null);
        }

        StatutCompteMembre statut = StatutDuCompte(compte.Actif, compte.MotDePasseDefini, compte.InvitationExpireLe, maintenant);
        return new CompteMembreDto(statut, compte.Email, compte.InvitationEnvoyeeLe, compte.InvitationExpireLe);
    }

    /// <summary>La même règle pour la fiche d'un membre et pour la liste des utilisateurs.</summary>
    internal static StatutCompteMembre StatutDuCompte(
        bool actif, bool motDePasseDefini, DateTimeOffset? invitationExpireLe, DateTimeOffset maintenant)
    {
        if (!actif)
        {
            return StatutCompteMembre.Desactive;
        }

        if (motDePasseDefini)
        {
            return StatutCompteMembre.Actif;
        }

        return invitationExpireLe > maintenant ? StatutCompteMembre.InvitationEnvoyee : StatutCompteMembre.InvitationExpiree;
    }
}

/// <summary>Ce que l'onglet Compte affiche : le statut du compte, et l'adresse à proposer pour l'invitation.</summary>
public sealed class ObtenirCompteMembre(IMembrePersonnelDepot membres, IServiceIdentite identite, TimeProvider horloge)
{
    public async Task<Resultat<CompteMembreDto>> ExecuterAsync(Guid membreId, CancellationToken ct = default)
    {
        MembrePersonnel? membre = await membres.TrouverAsync(membreId, ct);
        if (membre is null)
        {
            return Erreur.Introuvable("Le membre du personnel");
        }

        CompteMembre? compte = await identite.TrouverCompteDuMembreAsync(membre.Id, membre.Email, ct);
        return Resultat<CompteMembreDto>.Succes(CompteMembreDto.Depuis(compte, membre.Email, horloge.GetUtcNow()));
    }
}

/// <param name="Email">L'adresse où envoyer l'invitation : celle de la fiche par défaut, que le directeur peut corriger.</param>
public sealed record InviterMembrePersonnelCommande(Guid MembreId, string? Email);

/// <summary>
/// « Envoyer une invitation » : le directeur crée le compte d'un membre du personnel, sans mot de passe, et lui envoie
/// un lien pour le choisir lui-même. Le directeur ne connaît donc jamais le mot de passe de personne.
/// Le même bouton renvoie l'invitation tant qu'elle n'est pas acceptée : un nouveau lien remplace l'ancien.
/// </summary>
public sealed class InviterMembrePersonnel(
    IMembrePersonnelDepot membres,
    IServiceIdentite identite,
    IUniteDeTravail uniteDeTravail,
    IUniciteEmail unicite,
    ICentreCourant centreCourant,
    ICentreDepot centres,
    IEnvoyeurEmail envoyeur,
    ILiensFront liens,
    LimitesDuForfait limites,
    TimeProvider horloge)
{
    /// <summary>Trois jours : le temps de lire ses e-mails, même après un week-end.</summary>
    public static readonly TimeSpan DureeInvitation = TimeSpan.FromHours(72);

    public async Task<Resultat<CompteMembreDto>> ExecuterAsync(InviterMembrePersonnelCommande commande, CancellationToken ct = default)
    {
        MembrePersonnel? membre = await membres.TrouverAsync(commande.MembreId, ct);
        if (membre is null)
        {
            return Erreur.Introuvable("Le membre du personnel");
        }

        if (!membre.Actif)
        {
            return Erreur.Conflit("Ce membre du personnel est désactivé : réactivez-le avant de l'inviter.");
        }

        if (string.IsNullOrWhiteSpace(commande.Email))
        {
            return Erreur.Invalide("Saisissez l'adresse e-mail où envoyer l'invitation.");
        }

        CompteMembre? compte = await identite.TrouverCompteDuMembreAsync(membre.Id, membre.Email, ct);
        if (compte is { MotDePasseDefini: true } or { Actif: false })
        {
            return Erreur.Conflit("Ce membre a déjà un compte : il n'y a pas d'invitation à envoyer.");
        }

        Guid centreId = centreCourant.CentreId ?? Guid.Empty;
        if (await ControleEmail.PourMembreAsync(unicite, commande.Email, membre.Id, centreId, membre.Role == RolePersonnel.Directeur, ct)
            is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        // Renvoyer une invitation n'ajoute pas de compte : il existe déjà.
        if (compte is null && await limites.RefusAsync(RessourceForfait.Comptes, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        // L'adresse corrigée ici devient celle de la fiche : une seule adresse par personne dans Shwo.
        membre.ChangerEmail(commande.Email);
        string email = membre.Email!;
        await uniteDeTravail.SauvegarderAsync(ct);

        Guid compteId;
        if (compte is null)
        {
            Resultat<Guid> creation = await identite.CreerCompteInviteAsync(
                email, CompteSuitLaFiche.RoleDuCompte(membre.Role), membre.SiteId, membre.Id, ct);
            if (!creation.EstSucces)
            {
                return creation.Erreur!;
            }

            compteId = creation.Valeur;
        }
        else
        {
            if (!string.Equals(compte.Email, email, StringComparison.OrdinalIgnoreCase)
                && await identite.ChangerEmailAsync(compte.Id, email, ct) is { EstSucces: false } changement)
            {
                return changement.Erreur!;
            }

            compteId = compte.Id;
        }

        DateTimeOffset maintenant = horloge.GetUtcNow();
        DateTimeOffset expireLe = maintenant + DureeInvitation;
        string jeton = await identite.PreparerInvitationAsync(compteId, maintenant, expireLe, ct);

        Centre? centre = await centres.TrouverAsync(centreId, ct);
        MessageEmail message = ModelesEmail.Invitation(
            email, membre.Prenom, centre?.Nom ?? "Votre centre de langues", liens.CreerMotDePasse(jeton), expireLe);
        bool envoye = await envoyeur.EnvoyerAsync(message, ct);

        return Resultat<CompteMembreDto>.Succes(
            new CompteMembreDto(StatutCompteMembre.InvitationEnvoyee, email, maintenant, expireLe, envoye));
    }
}
