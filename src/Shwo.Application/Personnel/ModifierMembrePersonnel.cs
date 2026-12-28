using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Personnel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Personnel;

/// <param name="LanguesEnseignees">Pour un enseignant seulement : ignorées pour les autres postes.</param>
public sealed record ModifierMembrePersonnelCommande(
    Guid MembreId,
    string Nom,
    string Prenom,
    string Telephone,
    string? Email,
    IReadOnlyList<Guid> LanguesEnseignees,
    DossierPersonnelDto? Dossier);

/// <summary>
/// « Modifier » dans le menu de la liste : corriger l'identité, les coordonnées et les langues.
/// Le poste et le site se changent à part (<see cref="ChangerPosteMembrePersonnel"/>) : c'est une décision, pas une correction.
/// </summary>
public sealed class ModifierMembrePersonnel(
    IMembrePersonnelDepot membres,
    ILangueDepot langues,
    IUniteDeTravail uniteDeTravail,
    IUniciteEmail unicite,
    ICentreCourant centreCourant,
    TimeProvider horloge)
{
    public async Task<Resultat<MembrePersonnelDto>> ExecuterAsync(
        ModifierMembrePersonnelCommande commande,
        CancellationToken ct = default)
    {
        MembrePersonnel? membre = await membres.TrouverAsync(commande.MembreId, ct);
        if (membre is null)
        {
            return Erreur.Introuvable("Le membre du personnel");
        }

        Erreur? erreur = await VerificationPoste.LangueInconnueAsync(membre.Role, commande.LanguesEnseignees, langues, ct);
        if (erreur is not null)
        {
            return erreur;
        }

        if (await ControleEmail.PourMembreAsync(unicite, commande.Email, membre.Id, centreCourant.CentreId ?? Guid.Empty, membre.Role == RolePersonnel.Directeur, ct)
            is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        // Rien n'est sauvegardé si l'une des deux parties est refusée.
        membre.Completer(DossierPersonnelDto.Verifier(commande.Dossier, horloge.AujourdHui()));
        membre.Modifier(
            commande.Nom,
            commande.Prenom,
            Telephone.Creer(commande.Telephone),
            commande.Email,
            commande.LanguesEnseignees);

        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<MembrePersonnelDto>.Succes(MembrePersonnelDto.Depuis(membre));
    }
}
