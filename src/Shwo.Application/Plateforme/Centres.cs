using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Centres;

namespace Shwo.Application.Plateforme;

/// <param name="NomCentre">Le nom du nouveau centre de langues.</param>
/// <param name="EmailDirecteur">L'adresse de connexion de son premier directeur, où part son invitation.</param>
/// <param name="Abonnement">Obligatoire : chaque nouveau centre a un forfait.</param>
public sealed record CreerCentreCommande(
    string NomCentre, string EmailDirecteur, SaisieAbonnement? Abonnement);

/// <param name="EmailEnvoye">Faux si l'invitation n'est pas partie : le centre existe, il suffit de la renvoyer.</param>
public sealed record CentreCree(Guid CentreId, Guid DirecteurId, bool EmailEnvoye);

/// <summary>L'administrateur de la plateforme voit tous les centres : leur état et leur taille, rien de leurs données.</summary>
public sealed class ListerCentres(IPlateformeDepot plateforme, TimeProvider horloge)
{
    public Task<IReadOnlyList<CentrePlateformeDto>> ExecuterAsync(CancellationToken ct = default) =>
        plateforme.ListerCentresAsync(horloge.AujourdHui(), ct);
}

/// <summary>
/// L'administrateur de la plateforme ouvre un centre et lui donne son premier directeur, qui pourra ensuite
/// tout paramétrer lui-même. Le centre et le compte sont enregistrés ensemble, ou pas du tout :
/// un centre sans directeur serait inaccessible. Le directeur reçoit ensuite une invitation : il donne son nom et
/// choisit son mot de passe, que l'administrateur ne connaît jamais.
/// </summary>
/// <remarks>Le compte rejoint le nouveau centre, pas celui de l'administrateur.</remarks>
public sealed class CreerCentre(
    IPlateformeDepot plateforme,
    IForfaitDepot forfaits,
    IServiceIdentite identite,
    IUniciteEmail unicite,
    IUniteDeTravail uniteDeTravail,
    InviterDirecteur invitation,
    TimeProvider horloge)
{
    public async Task<Resultat<CentreCree>> ExecuterAsync(CreerCentreCommande commande, CancellationToken ct = default)
    {
        Centre centre;
        try
        {
            centre = Centre.Creer(commande.NomCentre, horloge.GetUtcNow());
        }
        catch (ArgumentException erreur)
        {
            return Erreur.Invalide(erreur.Message);
        }

        string email = InviterDirecteur.Normaliser(commande.EmailDirecteur);
        if (!InviterDirecteur.EstValide(email))
        {
            return InviterDirecteur.AdresseInvalide;
        }

        if (await ReglesAbonnements.ForfaitInconnuAsync(forfaits, commande.Abonnement, ct) is Erreur inconnu)
        {
            return inconnu;
        }

        SaisieAbonnement abonnement = commande.Abonnement!;
        centre.Abonner(Abonnement.Creer(abonnement.ForfaitId, abonnement.Debut, abonnement.Fin));

        // Le centre n'a encore personne : l'adresse ne doit servir nulle part ailleurs sur la plateforme.
        if (await ControleEmail.PourCompteAsync(unicite, email, centre.Id, apprenantId: null, ct) is Erreur dejaUtilisee)
        {
            return dejaUtilisee;
        }

        Resultat<Guid> directeur = await uniteDeTravail.EnTransactionAsync(async () =>
        {
            plateforme.AjouterCentre(centre);
            await uniteDeTravail.SauvegarderAsync(ct);
            return await identite.CreerDirecteurInviteAsync(email, centre.Id, ct);
        }, ct);
        if (!directeur.EstSucces)
        {
            return directeur.Erreur!;
        }

        // Après la transaction : un e-mail ne se reprend pas, il ne part que si le centre existe vraiment.
        bool envoye = await invitation.EnvoyerAsync(directeur.Valeur, email, centre.Nom, ct);
        return Resultat<CentreCree>.Succes(new CentreCree(centre.Id, directeur.Valeur, envoye));
    }
}

/// <summary>
/// Suspendre un centre (abonnement impayé…) ferme tout à ses comptes, sur-le-champ, même déjà connectés : ils gardent leur
/// session, mais l'API refuse chacune de leurs requêtes et leurs écrans affichent le blocage.
/// Ses données restent intactes, et la réactivation rend l'accès tel quel.
/// </summary>
public sealed class ChangerEtatCentre(
    IPlateformeDepot plateforme, IUniteDeTravail uniteDeTravail, ICentreCourant centreCourant, SignalAcces signal, TimeProvider horloge)
{
    public async Task<Resultat<CentrePlateformeDto>> SuspendreAsync(Guid centreId, CancellationToken ct = default)
    {
        // L'administrateur se couperait lui-même de la plateforme, sans personne pour le rétablir.
        if (centreCourant.CentreId == centreId)
        {
            return Erreur.Conflit("Vous ne pouvez pas suspendre votre propre centre : vous perdriez l'accès à la plateforme.");
        }

        return await ChangerAsync(centreId, centre => centre.Suspendre(), ct);
    }

    public Task<Resultat<CentrePlateformeDto>> ReactiverAsync(Guid centreId, CancellationToken ct = default) =>
        ChangerAsync(centreId, centre => centre.Reactiver(), ct);

    private async Task<Resultat<CentrePlateformeDto>> ChangerAsync(Guid centreId, Action<Centre> changement, CancellationToken ct)
    {
        Centre? centre = await plateforme.TrouverCentreAsync(centreId, ct);
        if (centre is null)
        {
            return Erreur.Introuvable("Le centre");
        }

        changement(centre);
        await uniteDeTravail.SauvegarderAsync(ct);
        signal.Signaler(centreId);

        CentrePlateformeDto apres = (await plateforme.ListerCentresAsync(horloge.AujourdHui(), ct)).Single(c => c.Id == centreId);
        return Resultat<CentrePlateformeDto>.Succes(apres);
    }
}
