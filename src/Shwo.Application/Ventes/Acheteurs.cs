using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Sites;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;
using Shwo.Domain.Ventes;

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
    public static AcheteurDto Depuis(Apprenant a) =>
        new(a.Id, TypeAcheteur.Apprenant, a.Nom, a.Prenom, a.Telephone.Valeur, a.PhotoModifieeLe);

    public static AcheteurDto Depuis(Client c) => new(c.Id, TypeAcheteur.Client, c.Nom, c.Prenom, c.Telephone.Valeur, null);
}

/// <param name="Texte">Le nom ou un morceau du téléphone. Vide : les premiers de la liste.</param>
public sealed record RechercherAcheteursRequete(string? Texte, Guid? SiteId);

/// <summary>Les apprenants et les clients d'un site dans une seule liste, par ordre alphabétique.</summary>
public sealed class RechercherAcheteurs(IApprenantDepot apprenants, IClientDepot clients, IPerimetreUtilisateur perimetre)
{
    public const int NombreMaxResultats = 20;

    public async Task<IReadOnlyList<AcheteurDto>> ExecuterAsync(RechercherAcheteursRequete requete, CancellationToken ct = default)
    {
        Guid? siteId = perimetre.SiteImpose ?? requete.SiteId;
        IEnumerable<AcheteurDto> tous = (await apprenants.ListerParSiteAsync(siteId, ct)).Select(AcheteurDto.Depuis)
            .Concat((await clients.ListerParSiteAsync(siteId, ct)).Select(AcheteurDto.Depuis));

        return tous
            .Where(a => Recherche.Correspond(a.Nom, a.Prenom, a.Telephone, requete.Texte))
            .OrderBy(a => a.Nom, Recherche.OrdreAlphabetique)
            .ThenBy(a => a.Prenom, Recherche.OrdreAlphabetique)
            .Take(NombreMaxResultats)
            .ToList();
    }
}

public sealed record EnregistrerClientCommande(string Nom, string Prenom, string Telephone, Guid SiteId);

/// <summary>Enregistre une personne qui vient acheter sans être apprenante : son nom et son téléphone suffisent.</summary>
public sealed class EnregistrerClient(
    IClientDepot clients, IApprenantDepot apprenants, ISiteDepot sites, IUniteDeTravail uniteDeTravail, IPerimetreUtilisateur perimetre)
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

        Client client = Client.Creer(commande.Nom, commande.Prenom, Telephone.Creer(commande.Telephone), site.Id);

        // Le même nom et le même numéro : c'est la même personne. Un numéro partagé en famille reste possible.
        bool dejaLa = (await clients.ListerParSiteAsync(site.Id, ct)).Any(c => EstLeMeme(client, c.Nom, c.Prenom, c.Telephone))
            || (await apprenants.ListerParSiteAsync(site.Id, ct)).Any(a => EstLeMeme(client, a.Nom, a.Prenom, a.Telephone));
        if (dejaLa)
        {
            return Erreur.Conflit($"{client.Prenom} {client.Nom} est déjà dans la liste, avec ce numéro.");
        }

        clients.Ajouter(client);
        await uniteDeTravail.SauvegarderAsync(ct);
        return Resultat<AcheteurDto>.Succes(AcheteurDto.Depuis(client));
    }

    private static bool EstLeMeme(Client client, string nom, string prenom, Telephone telephone) =>
        client.Telephone == telephone
        && Recherche.OrdreAlphabetique.Equals(client.Nom, nom)
        && Recherche.OrdreAlphabetique.Equals(client.Prenom, prenom);
}
