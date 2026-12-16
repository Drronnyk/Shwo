using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;

namespace Shwo.Application.Apprenants;

public sealed record ModifierApprenantCommande(
    Guid ApprenantId,
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    LangueInterface LangueInterface);

/// <summary>
/// Le crayon du menu de la liste : le secrétariat corrige la fiche d'un apprenant de son site
/// (une faute dans le nom, un nouveau numéro…). Le site ne change pas ici.
/// </summary>
public sealed class ModifierApprenant(
    IApprenantDepot apprenants,
    IUniteDeTravail uniteDeTravail,
    IPerimetreUtilisateur perimetre,
    IUniciteEmail unicite)
{
    public async Task<Resultat<ApprenantDto>> ExecuterAsync(ModifierApprenantCommande commande, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(commande.ApprenantId, ct);

        // Un autre site ou un apprenant archivé : pour la secrétaire, il n'existe pas.
        if (apprenant is null || apprenant.EstArchive || !perimetre.Autorise(apprenant.SiteId))
        {
            return Erreur.Introuvable("L'apprenant");
        }

        // Garder sa propre adresse est permis ; prendre celle d'un autre, même d'un autre centre, non.
        if (await ControleEmail.PourApprenantAsync(unicite, commande.Email, apprenant.Id, ct) is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        apprenant.Modifier(
            commande.Nom,
            commande.Prenom,
            Domain.ValueObjects.Telephone.Creer(commande.Telephone),
            commande.Email,
            commande.LangueInterface);

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<ApprenantDto>.Succes(ApprenantDto.Depuis(apprenant));
    }
}
