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
    LangueInterface LangueInterface,
    ProfilApprenantDto Profil);

/// <summary>
/// Le crayon du menu de la liste : le secrétariat corrige la fiche d'un apprenant de son site
/// (une faute dans le nom, un nouveau numéro…). Le site ne change pas ici.
/// </summary>
public sealed class ModifierApprenant(
    IApprenantDepot apprenants,
    IUniteDeTravail uniteDeTravail,
    IPerimetreUtilisateur perimetre,
    IUniciteEmail unicite,
    ICentreCourant centreCourant,
    TimeProvider horloge)
{
    public async Task<Resultat<ApprenantDto>> ExecuterAsync(ModifierApprenantCommande commande, CancellationToken ct = default)
    {
        Apprenant? apprenant = await apprenants.TrouverAsync(commande.ApprenantId, ct);

        // Un autre site ou un apprenant archivé : pour la secrétaire, il n'existe pas.
        if (apprenant is null || apprenant.EstArchive || !perimetre.Autorise(apprenant.SiteId))
        {
            return Erreur.Introuvable("L'apprenant");
        }

        // Garder sa propre adresse est permis ; prendre celle d'une autre personne du centre, non.
        if (await ControleEmail.PourApprenantAsync(unicite, commande.Email, apprenant.Id, centreCourant.CentreId ?? Guid.Empty, ct)
            is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        // Vérifié avant de toucher à la fiche : une saisie refusée ne change rien.
        ProfilApprenant profil = commande.Profil.VersDomaine(horloge.AujourdHui());

        apprenant.Modifier(
            commande.Nom,
            commande.Prenom,
            Domain.ValueObjects.Telephone.Creer(commande.Telephone),
            commande.Email,
            commande.LangueInterface);
        apprenant.Renseigner(profil);

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<ApprenantDto>.Succes(ApprenantDto.Depuis(apprenant, avecPiece: true));
    }
}
