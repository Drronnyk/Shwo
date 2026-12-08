using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Inscriptions;

/// <param name="DateDebut">Facultative : par défaut, aujourd'hui.</param>
public sealed record InscrireApprenantCommande(Guid ApprenantId, Guid TarifId, DateOnly? DateDebut);

/// <summary>
/// US-06 : la secrétaire inscrit un apprenant à une langue et un niveau, dans son site.
/// </summary>
public sealed class InscrireApprenant(
    IApprenantDepot apprenants,
    ITarifDepot tarifs,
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

        Tarif? tarif = await tarifs.TrouverAsync(commande.TarifId, ct);
        if (tarif is null)
        {
            return Erreur.Introuvable("Le tarif");
        }

        DateOnly dateDebut = commande.DateDebut ?? horloge.AujourdHui();
        Inscription inscription = Inscription.Creer(apprenant.Id, apprenant.SiteId, tarif, dateDebut);

        inscriptions.Ajouter(inscription);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(inscription.Id);
    }
}
