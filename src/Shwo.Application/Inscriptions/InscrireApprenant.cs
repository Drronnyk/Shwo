using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Inscriptions;

/// <param name="DateDebut">Facultative : par défaut, aujourd'hui.</param>
public sealed record InscrireApprenantCommande(Guid ApprenantId, Guid LangueId, Niveau Niveau, DateOnly? DateDebut);

/// <summary>
/// US-06 : la secrétaire inscrit un apprenant à une langue et un niveau, dans son site.
/// Le prix vient de la grille du site, les frais d'inscription du centre, le nombre de mensualités de la langue :
/// tout est copié dans l'inscription, qui ne bouge plus si le référentiel change ensuite.
/// </summary>
public sealed class InscrireApprenant(
    IApprenantDepot apprenants,
    ILangueDepot langues,
    ITarifDepot tarifs,
    IParametresCentreDepot parametres,
    IInscriptionDepot inscriptions,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<Guid>> ExecuterAsync(InscrireApprenantCommande commande, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(commande.ApprenantId, ct);
        if (apprenant is null || !perimetre.Autorise(apprenant.SiteId))
        {
            return Erreur.Introuvable("L'apprenant");
        }

        Langue? langue = await langues.TrouverAsync(commande.LangueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        if (!langue.EstActiveSur(apprenant.SiteId))
        {
            return Erreur.Invalide($"{langue.Nom} n'est pas ouverte sur le site de l'apprenant.");
        }

        if (!langue.Propose(commande.Niveau))
        {
            return Erreur.Invalide($"{langue.Nom} ne propose pas le niveau {commande.Niveau}.");
        }

        Tarif? tarif = await tarifs.TrouverAsync(langue.Id, apprenant.SiteId, commande.Niveau, ct);
        if (tarif is null)
        {
            return Erreur.Invalide(
                $"{langue.Nom} {commande.Niveau} n'a pas encore de prix sur ce site : le directeur doit le fixer dans l'onglet Langues.");
        }

        ParametresCentre centre = await parametres.ObtenirAsync(ct);
        DateOnly dateDebut = commande.DateDebut ?? horloge.AujourdHui();
        Inscription inscription = Inscription.Creer(
            apprenant.Id, apprenant.SiteId, tarif, centre.FraisInscription, dateDebut, langue.NombreEcheances);

        inscriptions.Ajouter(inscription);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(inscription.Id);
    }
}
