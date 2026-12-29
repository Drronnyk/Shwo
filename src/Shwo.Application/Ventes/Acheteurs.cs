using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Sites;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Ventes;

public enum TypeAcheteur
{
    Apprenant,

    /// <summary>Une personne qui achète sans suivre de cours.</summary>
    Client,
}

/// <summary>À qui l'on vend au comptoir : un apprenant ou un client.</summary>
public sealed record AcheteurDto(
    Guid Id, TypeAcheteur Type, string Nom, string Prenom, string Telephone, DateTimeOffset? PhotoModifieeLe)
{
    public static AcheteurDto Depuis(Apprenant a) => new(
        a.Id, a.EstClient ? TypeAcheteur.Client : TypeAcheteur.Apprenant, a.Nom, a.Prenom, a.Telephone.Valeur, a.PhotoModifieeLe);
}

/// <param name="Texte">Le nom ou un morceau du téléphone. Vide : les premiers de la liste.</param>
public sealed record RechercherAcheteursRequete(string? Texte, Guid? SiteId);

/// <summary>Les apprenants et les clients d'un site dans une seule liste, par ordre alphabétique.</summary>
public sealed class RechercherAcheteurs(IApprenantDepot apprenants, IPerimetreUtilisateur perimetre)
{
    public const int NombreMaxResultats = 20;

    public async Task<IReadOnlyList<AcheteurDto>> ExecuterAsync(RechercherAcheteursRequete requete, CancellationToken ct = default)
    {
        Guid? siteId = perimetre.SiteImpose ?? requete.SiteId;
        return (await apprenants.ListerParSiteAsync(siteId, ct))
            .Select(AcheteurDto.Depuis)
            .Where(a => Recherche.Correspond(a.Nom, a.Prenom, a.Telephone, requete.Texte))
            .OrderBy(a => a.Nom, Recherche.OrdreAlphabetique)
            .ThenBy(a => a.Prenom, Recherche.OrdreAlphabetique)
            .Take(NombreMaxResultats)
            .ToList();
    }
}

public sealed record EnregistrerClientCommande(string Nom, string Prenom, string Telephone, Guid SiteId);

/// <summary>
/// Enregistre une personne qui vient acheter sans être apprenante : son nom et son téléphone suffisent.
/// Elle rejoint la liste des apprenants, marquée « Client », sans compter dans la limite du forfait.
/// </summary>
public sealed class EnregistrerClient(
    IApprenantDepot apprenants, ISiteDepot sites, IUniteDeTravail uniteDeTravail, IPerimetreUtilisateur perimetre)
{
    public async Task<Resultat<AcheteurDto>> ExecuterAsync(EnregistrerClientCommande commande, CancellationToken ct = default)
    {
        Site? site = perimetre.Autorise(commande.SiteId) ? await sites.TrouverAsync(commande.SiteId, ct) : null;
        if (site is null)
        {
            return Erreur.Introuvable("Le site");
        }

        if (SiteFerme.Refus(site, "nouveaux clients") is Erreur ferme)
        {
            return ferme;
        }

        Apprenant client = Apprenant.CreerClient(commande.Nom, commande.Prenom, Telephone.Creer(commande.Telephone), site.Id);

        // Le même nom et le même numéro : c'est la même personne. Un numéro partagé en famille reste possible.
        bool dejaLa = (await apprenants.ListerParSiteAsync(site.Id, ct)).Any(a => EstLeMeme(client, a));
        if (dejaLa)
        {
            return Erreur.Conflit($"{client.Prenom} {client.Nom} est déjà dans la liste, avec ce numéro.");
        }

        apprenants.Ajouter(client);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<AcheteurDto>.Succes(AcheteurDto.Depuis(client));
    }

    private static bool EstLeMeme(Apprenant a, Apprenant b) =>
        a.Telephone == b.Telephone
        && Recherche.OrdreAlphabetique.Equals(a.Nom, b.Nom)
        && Recherche.OrdreAlphabetique.Equals(a.Prenom, b.Prenom);
}
