using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Application.Plateforme;
using Shwo.Domain.Personnel;

namespace Shwo.Application.Personnel;

/// <summary>
/// « Désactiver » ou « Réactiver » dans le menu de la liste. On ne supprime jamais une fiche :
/// le nom d'un ancien enseignant doit rester lisible dans l'historique des cours.
/// Le compte de connexion suit : un membre désactivé ne peut plus se connecter, et ses sessions sont coupées.
/// </summary>
public sealed class ChangerActivationMembrePersonnel(
    IMembrePersonnelDepot membres,
    IUniteDeTravail uniteDeTravail,
    IServiceIdentite identite,
    LimitesDuForfait limites)
{
    public async Task<Resultat<MembrePersonnelDto>> ExecuterAsync(Guid id, bool actif, CancellationToken ct = default)
    {
        MembrePersonnel? membre = await membres.TrouverAsync(id, ct);
        if (membre is null)
        {
            return Erreur.Introuvable("Le membre du personnel");
        }

        if (membre.Actif == actif)
        {
            return Erreur.Conflit(actif
                ? $"{membre.Prenom} {membre.Nom} est déjà actif."
                : $"{membre.Prenom} {membre.Nom} est déjà désactivé.");
        }

        // Réactiver la fiche rouvre aussi son compte, s'il en a un.
        if (actif
            && await identite.TrouverCompteDuMembreAsync(membre.Id, membre.Email, ct) is { Actif: false }
            && await limites.RefusAsync(RessourceForfait.Comptes, ct) is Erreur limiteAtteinte)
        {
            return limiteAtteinte;
        }

        if (actif)
        {
            membre.Reactiver();
        }
        else
        {
            membre.Desactiver();
        }

        await uniteDeTravail.SauvegarderAsync(ct);
        await CompteSuitLaFiche.AlignerActivationAsync(identite, membre, ct);

        return Resultat<MembrePersonnelDto>.Succes(MembrePersonnelDto.Depuis(membre));
    }
}
