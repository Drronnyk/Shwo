using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;

namespace Shwo.Application.Apprenants;

/// <param name="Email">L'e-mail de connexion. Null : celui de la fiche de l'apprenant.</param>
/// <param name="MotDePasse">Un mot de passe provisoire, que l'apprenant change ensuite lui-même.</param>
public sealed record CreerCompteApprenantCommande(Guid ApprenantId, string? Email, string MotDePasse);

/// <summary>
/// US-12 : au guichet, la secrétaire ouvre à l'apprenant un accès à son espace en lecture seule.
/// Un apprenant a au plus un compte.
/// </summary>
public sealed class CreerCompteApprenant(
    IApprenantDepot apprenants,
    IServiceIdentite identite,
    IPerimetreUtilisateur perimetre,
    IUniciteEmail unicite,
    ICentreCourant centreCourant,
    ISiteDepot sites)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerCompteApprenantCommande commande, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(commande.ApprenantId, ct);
        if (apprenant is null || !perimetre.Autorise(apprenant.SiteId))
        {
            return Erreur.Introuvable("L'apprenant");
        }

        if (await sites.TrouverAsync(apprenant.SiteId, ct) is Domain.Referentiel.Site site
            && Sites.SiteFerme.Refus(site, "nouveaux comptes") is Erreur ferme)
        {
            return ferme;
        }

        if (await identite.CompteApprenantExisteAsync(apprenant.Id, ct))
        {
            return Erreur.Conflit("Cet apprenant a déjà un compte. Pour un oubli, le directeur peut réinitialiser son mot de passe.");
        }

        string email = (string.IsNullOrWhiteSpace(commande.Email) ? apprenant.Email : commande.Email)?.Trim() ?? string.Empty;
        if (email.Length == 0)
        {
            return Erreur.Invalide("Cet apprenant n'a pas d'e-mail sur sa fiche : indiquez-en un pour son compte.");
        }

        // Le compte reprend l'adresse de la fiche de cet apprenant ; toute autre adresse déjà prise est refusée.
        Guid centre = centreCourant.CentreId ?? Guid.Empty;
        if (await ControleEmail.PourCompteAsync(unicite, email, centre, apprenant.Id, ct) is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        return await identite.CreerCompteApprenantAsync(email, commande.MotDePasse, apprenant.Id, apprenant.SiteId, ct);
    }
}
