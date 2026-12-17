using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Inscriptions;

/// <param name="DateDebut">Facultative : par défaut, aujourd'hui.</param>
public sealed record InscrireApprenantCommande(Guid ApprenantId, Guid LangueId, Niveau Niveau, DateOnly? DateDebut);

/// <summary>
/// US-06 : la secrétaire inscrit un apprenant à une langue et un niveau, dans son site.
/// Le prix du niveau vient de la grille du site, les frais d'inscription et la durée du niveau de la langue :
/// tout est copié dans l'inscription, qui ne bouge plus si le référentiel change ensuite.
/// </summary>
public sealed class InscrireApprenant(
    IApprenantDepot apprenants,
    ILangueDepot langues,
    ITarifDepot tarifs,
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre,
    ISiteDepot sites)
{
    public async Task<Resultat<Guid>> ExecuterAsync(InscrireApprenantCommande commande, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(commande.ApprenantId, ct);
        if (apprenant is null || !perimetre.Autorise(apprenant.SiteId))
        {
            return Erreur.Introuvable("L'apprenant");
        }

        Resultat<Inscription> preparee = await PreparerAsync(apprenant, commande.LangueId, commande.Niveau, commande.DateDebut, null, ct);
        if (!preparee.EstSucces)
        {
            return preparee.Erreur!;
        }

        inscriptions.Ajouter(preparee.Valeur!);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(preparee.Valeur!.Id);
    }

    /// <summary>
    /// Vérifie la langue, le niveau et le prix, puis construit l'inscription, sans l'enregistrer :
    /// le passage au niveau suivant s'en sert pour tout sauvegarder d'un coup avec la fin de l'ancien niveau.
    /// </summary>
    /// <param name="frais">Null : les frais d'inscription de la langue. Zéro : aucun (le niveau suivant d'une même langue).</param>
    internal async Task<Resultat<Inscription>> PreparerAsync(
        Apprenant apprenant, Guid langueId, Niveau niveau, DateOnly? dateDebut, Montant? frais, CancellationToken ct)
    {
        // Un site fermé garde ses inscriptions en cours, mais n'en prend plus de nouvelles (niveau suivant compris).
        Site? site = await sites.TrouverAsync(apprenant.SiteId, ct);
        if (site is not null && Sites.SiteFerme.Refus(site, "nouvelles inscriptions") is Erreur ferme)
        {
            return ferme;
        }

        Langue? langue = await langues.TrouverAsync(langueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        if (!langue.EstActiveSur(apprenant.SiteId))
        {
            return Erreur.Invalide($"{langue.Nom} n'est pas ouverte sur le site de l'apprenant.");
        }

        if (!langue.Propose(niveau))
        {
            return Erreur.Invalide($"{langue.Nom} ne propose pas le niveau {niveau}.");
        }

        Tarif? tarif = await tarifs.TrouverAsync(langue.Id, apprenant.SiteId, niveau, ct);
        if (tarif is null)
        {
            return Erreur.Invalide(
                $"{langue.Nom} {niveau} n'a pas encore de prix sur ce site : le directeur doit le fixer dans l'onglet Langues.");
        }

        int dureeSemaines = langue.DureeEnSemaines(niveau)!.Value;
        return Resultat<Inscription>.Succes(Inscription.Creer(
            apprenant.Id, apprenant.SiteId, tarif, frais ?? langue.FraisInscription, dateDebut ?? horloge.AujourdHui(), dureeSemaines));
    }
}
