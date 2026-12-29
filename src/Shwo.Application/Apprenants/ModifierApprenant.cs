using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;

namespace Shwo.Application.Apprenants;

/// <param name="Profil">Null pour un client dont on corrige seulement les coordonnées : son profil reste tel quel.</param>
public sealed record ModifierApprenantCommande(
    Guid ApprenantId,
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    LangueInterface LangueInterface,
    ProfilApprenantDto? Profil);

/// <summary>
/// Le crayon du menu de la liste : le secrétariat corrige la fiche d'un apprenant de son site
/// (une faute dans le nom, un nouveau numéro…). Le site ne change pas ici.
/// </summary>
public sealed class ModifierApprenant(
    IApprenantDepot apprenants,
    IUniteDeTravail uniteDeTravail,
    IPerimetreUtilisateur perimetre,
    IUniciteEmail unicite,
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

        // Garder sa propre adresse est permis ; prendre celle d'un autre, même d'un autre centre, non.
        if (await ControleEmail.PourApprenantAsync(unicite, commande.Email, apprenant.Id, ct) is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        // Vérifié avant de toucher à la fiche : une saisie refusée ne change rien.
        if (commande.Profil is null && !apprenant.EstClient)
        {
            return Erreur.Invalide("La pièce d'identité et la date de naissance sont obligatoires pour un apprenant.");
        }

        ProfilApprenant? profil = commande.Profil?.VersDomaine(horloge.AujourdHui());

        apprenant.Modifier(
            commande.Nom,
            commande.Prenom,
            Domain.ValueObjects.Telephone.Creer(commande.Telephone),
            commande.Email,
            commande.LangueInterface);
        if (profil is not null)
        {
            apprenant.Renseigner(profil);
        }

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<ApprenantDto>.Succes(ApprenantDto.Depuis(apprenant, avecPiece: true));
    }
}
