using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Personnel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Personnel;

/// <param name="SiteId">Ignoré pour un directeur.</param>
/// <param name="LanguesEnseignees">Pour un enseignant seulement : ignorées pour les autres postes.</param>
public sealed record EnregistrerMembrePersonnelCommande(
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    RolePersonnel Role,
    Guid? SiteId,
    IReadOnlyList<Guid> LanguesEnseignees,
    DossierPersonnelDto? Dossier);

/// <summary>
/// Le directeur enregistre la fiche d'un nouveau membre du personnel. Il arrive à l'instant de l'enregistrement.
/// </summary>
/// <remarks>Le compte de connexion n'est pas créé ici : une fiche peut exister sans accès à Shwo.</remarks>
public sealed class EnregistrerMembrePersonnel(
    IMembrePersonnelDepot membres,
    ISiteDepot sites,
    ILangueDepot langues,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IUniciteEmail unicite,
    ICentreCourant centreCourant)
{
    public async Task<Resultat<MembrePersonnelDto>> ExecuterAsync(
        EnregistrerMembrePersonnelCommande commande,
        CancellationToken ct = default)
    {
        Erreur? erreur = await VerificationPoste.SiteInconnuAsync(commande.Role, commande.SiteId, sites, ct)
            ?? await VerificationPoste.LangueInconnueAsync(commande.Role, commande.LanguesEnseignees, langues, ct);
        if (erreur is not null)
        {
            return erreur;
        }

        // Une adresse e-mail ne sert qu'une fois dans le centre (et sur Shwo pour un directeur) ; seul le compte de ce membre peut la reprendre.
        if (await ControleEmail.PourMembreAsync(unicite, commande.Email, membreId: null, centreCourant.CentreId ?? Guid.Empty, commande.Role == RolePersonnel.Directeur, ct)
            is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        MembrePersonnel membre = MembrePersonnel.Creer(
            commande.Nom,
            commande.Prenom,
            Telephone.Creer(commande.Telephone),
            commande.Email,
            commande.Role,
            commande.SiteId,
            commande.LanguesEnseignees,
            horloge.GetUtcNow());

        membre.Completer(DossierPersonnelDto.Verifier(commande.Dossier, horloge.AujourdHui()));

        membres.Ajouter(membre);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<MembrePersonnelDto>.Succes(MembrePersonnelDto.Depuis(membre));
    }
}
