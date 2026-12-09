using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Referentiel;

public sealed record TarifDto(Guid Id, Guid LangueId, Niveau Niveau, decimal Mensualite, decimal FraisInscription)
{
    public static TarifDto Depuis(Tarif tarif) => new(
        tarif.Id, tarif.LangueId, tarif.Niveau, tarif.Mensualite.Valeur, tarif.FraisInscription.Valeur);
}

public sealed record CreerTarifCommande(Guid LangueId, Niveau Niveau, decimal Mensualite, decimal FraisInscription);

/// <summary>
/// US-03 : le directeur fixe la mensualité et les frais d'inscription d'une langue à un niveau.
/// Un seul tarif par langue et par niveau.
/// </summary>
public sealed class CreerTarif(ILangueDepot langues, ITarifDepot tarifs, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerTarifCommande commande, CancellationToken ct = default)
    {
        if (await langues.TrouverAsync(commande.LangueId, ct) is null)
        {
            return Erreur.Introuvable("La langue");
        }

        if (await tarifs.ExisteAsync(commande.LangueId, commande.Niveau, ct))
        {
            return Erreur.Conflit($"Un tarif existe déjà pour cette langue au niveau {commande.Niveau}.");
        }

        Tarif tarif = Tarif.Creer(
            commande.LangueId,
            commande.Niveau,
            Montant.Creer(commande.Mensualite),
            Montant.Creer(commande.FraisInscription));

        tarifs.Ajouter(tarif);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(tarif.Id);
    }
}

public sealed record ModifierTarifCommande(Guid TarifId, decimal Mensualite, decimal FraisInscription);

/// <summary>
/// US-03 : le directeur change les montants d'un tarif. La langue et le niveau, eux, ne changent pas.
/// Les inscriptions existantes ne sont pas touchées : elles ont copié le tarif à leur création.
/// </summary>
public sealed class ModifierTarif(ITarifDepot tarifs, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<TarifDto>> ExecuterAsync(ModifierTarifCommande commande, CancellationToken ct = default)
    {
        Tarif? tarif = await tarifs.TrouverAsync(commande.TarifId, ct);
        if (tarif is null)
        {
            return Erreur.Introuvable("Le tarif");
        }

        tarif.ModifierMontants(Montant.Creer(commande.Mensualite), Montant.Creer(commande.FraisInscription));
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<TarifDto>.Succes(TarifDto.Depuis(tarif));
    }
}

public sealed class ListerTarifs(ITarifDepot tarifs)
{
    public async Task<IReadOnlyList<TarifDto>> ExecuterAsync(CancellationToken ct = default) =>
        (await tarifs.ListerAsync(ct)).Select(TarifDto.Depuis).ToList();
}
