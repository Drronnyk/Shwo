using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Personnel;

/// <param name="SiteId">Ignoré pour un directeur.</param>
/// <param name="LanguesEnseignees">Pour un enseignant seulement.</param>
public sealed record ChangerPosteMembrePersonnelCommande(
    Guid MembreId,
    RolePersonnel Role,
    Guid? SiteId,
    IReadOnlyList<Guid> LanguesEnseignees);

/// <summary>« Changer le rôle ou le site » dans le menu de la liste : une mutation, une promotion…</summary>
public sealed class ChangerPosteMembrePersonnel(
    IMembrePersonnelDepot membres,
    ISiteDepot sites,
    ILangueDepot langues,
    IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<MembrePersonnelDto>> ExecuterAsync(
        ChangerPosteMembrePersonnelCommande commande,
        CancellationToken ct = default)
    {
        MembrePersonnel? membre = await membres.TrouverAsync(commande.MembreId, ct);
        if (membre is null)
        {
            return Erreur.Introuvable("Le membre du personnel");
        }

        Erreur? erreur = await VerificationPoste.SiteInconnuAsync(commande.Role, commande.SiteId, sites, ct)
            ?? await VerificationPoste.LangueInconnueAsync(commande.Role, commande.LanguesEnseignees, langues, ct);
        if (erreur is not null)
        {
            return erreur;
        }

        membre.ChangerDeRole(commande.Role, commande.SiteId, commande.LanguesEnseignees);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<MembrePersonnelDto>.Succes(MembrePersonnelDto.Depuis(membre));
    }
}
