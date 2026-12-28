using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Apprenants;

public sealed record EnregistrerApprenantCommande(
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    LangueInterface LangueInterface,
    Guid SiteId,
    ProfilApprenantDto Profil);

/// <param name="ApprenantId">L'Id du nouvel apprenant.</param>
/// <param name="TelephoneDejaConnu">
/// Vrai si un autre apprenant a déjà ce numéro (frères et sœurs, parent…) :
/// c'est un avertissement pour la secrétaire, pas une erreur.
/// </param>
public sealed record ApprenantEnregistre(Guid ApprenantId, bool TelephoneDejaConnu);

/// <summary>
/// US-04 : la secrétaire enregistre un nouvel apprenant.
/// </summary>
public sealed class EnregistrerApprenant(
    IApprenantDepot apprenants,
    ISiteDepot sites,
    IUniteDeTravail uniteDeTravail,
    IPerimetreUtilisateur perimetre,
    IUniciteEmail unicite,
    ICentreCourant centreCourant,
    LimitesDuForfait limites,
    TimeProvider horloge)
{
    public async Task<Resultat<ApprenantEnregistre>> ExecuterAsync(
        EnregistrerApprenantCommande commande,
        CancellationToken ct = default)
    {
        // Ici la secrétaire choisit elle-même le site : un autre site est une demande interdite, pas une donnée cachée.
        if (!perimetre.Autorise(commande.SiteId))
        {
            return Erreur.Interdit("Vous ne pouvez enregistrer un apprenant que dans votre site.");
        }

        Site? site = await sites.TrouverAsync(commande.SiteId, ct);
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        if (Sites.SiteFerme.Refus(site, "nouveaux apprenants") is Erreur ferme)
        {
            return ferme;
        }

        // Une adresse e-mail ne sert qu'une fois dans le centre.
        if (await ControleEmail.PourApprenantAsync(unicite, commande.Email, apprenantId: null, centreCourant.CentreId ?? Guid.Empty, ct)
            is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        if (await limites.RefusAsync(RessourceForfait.Etudiants, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        Telephone telephone = Domain.ValueObjects.Telephone.Creer(commande.Telephone);
        Apprenant apprenant = Apprenant.Creer(
            commande.Nom,
            commande.Prenom,
            telephone,
            commande.Email,
            commande.LangueInterface,
            site.Id);
        apprenant.Renseigner(commande.Profil.VersDomaine(horloge.AujourdHui()));

        bool telephoneDejaConnu = await apprenants.TelephoneExisteAsync(telephone, ct);

        apprenants.Ajouter(apprenant);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<ApprenantEnregistre>.Succes(new ApprenantEnregistre(apprenant.Id, telephoneDejaConnu));
    }
}
