using System.Globalization;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;

namespace Shwo.Application.Apprenants;

/// <summary>
/// La poubelle du menu de la liste : le directeur retire un apprenant de la liste.
/// </summary>
/// <remarks>
/// Rien n'est effacé en base : l'apprenant est archivé, et ses inscriptions, ses paiements et ses reçus
/// restent consultables. On n'archive qu'un dossier clos (aucune formation en cours, rien à payer) :
/// sinon une dette ou un cours suivi disparaîtraient de la liste sans être réglés.
/// </remarks>
public sealed class ArchiverApprenant(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    IServiceIdentite identite,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public async Task<Resultat<ApprenantDto>> ExecuterAsync(Guid apprenantId, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(apprenantId, ct);
        if (apprenant is null || apprenant.EstArchive || !perimetre.Autorise(apprenant.SiteId))
        {
            return Erreur.Introuvable("L'apprenant");
        }

        IReadOnlyList<Inscription> sesInscriptions = await inscriptions.ListerParApprenantAsync(apprenant.Id, ct);
        DateOnly aujourdHui = horloge.AujourdHui();
        foreach (Inscription inscription in sesInscriptions)
        {
            // Au cas où la tâche de nuit n'est pas encore passée : même calcul que la liste, sans sauvegarde.
            inscription.GenererEcheancesJusquAu(aujourdHui);
        }

        if (sesInscriptions.Any(i => i.Statut != StatutInscription.Terminee))
        {
            return Erreur.Conflit(
                $"{apprenant.Prenom} {apprenant.Nom} a encore une formation en cours : terminez-la avant de l'archiver.");
        }

        decimal resteAPayer = sesInscriptions.Sum(i => i.ResteAPayer.Valeur);
        if (resteAPayer > 0)
        {
            return Erreur.Conflit(
                $"{apprenant.Prenom} {apprenant.Nom} a encore un reste à payer de {resteAPayer.ToString("N0", Francais)} FCFA : "
                + "réglez-le ou annulez-le avant de l'archiver.");
        }

        apprenant.Archiver(horloge.GetUtcNow());
        await uniteDeTravail.SauvegarderAsync(ct);

        // Un apprenant archivé ne doit plus pouvoir ouvrir son espace.
        CompteDto? compte = (await identite.ListerAsync(ct)).FirstOrDefault(c => c.ApprenantId == apprenant.Id);
        if (compte is { Actif: true })
        {
            await identite.DefinirActifAsync(compte.Id, actif: false, ct);
        }

        return Resultat<ApprenantDto>.Succes(ApprenantDto.Depuis(apprenant));
    }
}
