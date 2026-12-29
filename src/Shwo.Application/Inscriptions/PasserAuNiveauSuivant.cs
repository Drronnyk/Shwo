using System.Globalization;
using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Inscriptions;

/// <param name="InscriptionId">Le niveau fini et soldé.</param>
/// <param name="SessionId">La session du niveau d'après, dans la même langue et le même site.</param>
public sealed record PasserAuNiveauSuivantCommande(Guid InscriptionId, Guid SessionId);

/// <summary>
/// « Débuter le niveau suivant » : quand un niveau est fini et entièrement payé, l'apprenant s'inscrit au niveau
/// d'après dans la même langue, et l'ancien dossier se termine à la fin de son niveau, le tout d'un seul enregistrement.
/// Un dossier déjà terminé peut continuer aussi, et l'avance laissée sur l'ancien niveau passe sur le nouveau.
/// </summary>
/// <remarks>
/// Les frais d'inscription ne se paient qu'une fois par langue : le niveau suivant ne coûte que son prix.
/// La place, le prix et le délai des retardataires sont vérifiés comme pour une inscription ordinaire.
/// </remarks>
public sealed class PasserAuNiveauSuivant(
    IApprenantDepot apprenants,
    IInscriptionDepot inscriptions,
    InscrireApprenant inscrire,
    IUniteDeTravail uniteDeTravail,
    TimeProvider horloge,
    IPerimetreUtilisateur perimetre)
{
    private static readonly CultureInfo Francais = CultureInfo.GetCultureInfo("fr-FR");

    public Task<Resultat<Guid>> ExecuterAsync(PasserAuNiveauSuivantCommande commande, CancellationToken ct = default) =>
        uniteDeTravail.EnTransactionAsync(() => PasserAsync(commande, ct), ct);

    private async Task<Resultat<Guid>> PasserAsync(PasserAuNiveauSuivantCommande commande, CancellationToken ct)
    {
        Inscription? actuelle = await inscriptions.TrouverAsync(commande.InscriptionId, ct);
        if (actuelle is null || !perimetre.Autorise(actuelle.SiteId))
        {
            return Erreur.Introuvable("L'inscription");
        }

        DateOnly aujourdHui = horloge.AujourdHui();
        if (!actuelle.EstPretePourLeNiveauSuivant(aujourdHui))
        {
            return Erreur.Conflit(Raison(actuelle, aujourdHui));
        }

        if (DejaSuivi(actuelle, await inscriptions.ListerParApprenantAsync(actuelle.ApprenantId, ct)))
        {
            return Erreur.Conflit("L'apprenant est déjà inscrit à un niveau plus haut dans cette langue.");
        }

        Apprenant? apprenant = await apprenants.TrouverAsync(actuelle.ApprenantId, ct);
        if (apprenant is null)
        {
            return Erreur.Introuvable("L'apprenant");
        }

        Resultat<Inscription> suivante = await inscrire.PreparerAsync(
            apprenant, commande.SessionId, null, Montant.Zero, ct, (actuelle.LangueId, actuelle.Niveau.Suivant()!.Value));
        if (!suivante.EstSucces)
        {
            return suivante.Erreur!;
        }

        actuelle.ContinuerDans(suivante.Valeur!);
        inscriptions.Ajouter(suivante.Valeur!);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(suivante.Valeur!.Id);
    }

    /// <summary>L'apprenant a déjà continué dans cette langue : son ancien niveau ne propose plus la suite.</summary>
    internal static bool DejaSuivi(Inscription inscription, IEnumerable<Inscription> deLApprenant) =>
        deLApprenant.Any(i => i.LangueId == inscription.LangueId
            && i.Examen is null
            && i.Niveau > inscription.Niveau
            && i.Statut != StatutInscription.Annulee);

    /// <summary>Ce qui manque, dit simplement : c'est ce que la secrétaire lira.</summary>
    private static string Raison(Inscription inscription, DateOnly aujourdHui)
    {
        if (inscription.Statut is StatutInscription.Suspendue or StatutInscription.Annulee)
        {
            return "Seule une inscription en cours ou terminée peut passer au niveau suivant.";
        }

        if (inscription.DateFin < inscription.DateFinNiveau)
        {
            return $"Le niveau {inscription.Niveau} n'a pas été suivi jusqu'au bout.";
        }

        if (inscription.Examen is not null)
        {
            return "Une préparation d'examen n'a pas de niveau suivant.";
        }

        if (inscription.Niveau.Suivant() is null)
        {
            return "Le C2 est le dernier niveau : il n'y a pas de niveau suivant.";
        }

        if (inscription.ResteAPayer > Montant.Zero)
        {
            string reste = inscription.ResteAPayer.Valeur.ToString("N0", Francais).Replace('\u202f', ' ').Replace('\u00a0', ' ');
            return $"Il reste {reste} FCFA à régler avant de passer au niveau suivant.";
        }

        return $"Le niveau {inscription.Niveau} se termine le {inscription.DateFinNiveau.ToString("dd/MM/yyyy", Francais)} : "
            + "le niveau suivant pourra commencer à partir de cette date.";
    }
}
