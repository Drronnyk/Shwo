using Shwo.Application.Abstractions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Referentiel;

public sealed record ParametresCentreDto(decimal FraisInscription);

public sealed class ObtenirParametresCentre(IParametresCentreDepot parametres)
{
    public async Task<ParametresCentreDto> ExecuterAsync(CancellationToken ct = default) =>
        new((await parametres.ObtenirAsync(ct)).FraisInscription.Valeur);
}

public sealed record ModifierFraisInscriptionCommande(decimal FraisInscription);

/// <summary>
/// Le directeur fixe les frais d'inscription du centre : les mêmes pour toutes les langues et tous les sites,
/// payés une fois au début de chaque inscription. Zéro : pas de frais.
/// </summary>
public sealed class ModifierFraisInscription(IParametresCentreDepot parametres, IUniteDeTravail uniteDeTravail)
{
    public async Task<ParametresCentreDto> ExecuterAsync(ModifierFraisInscriptionCommande commande, CancellationToken ct = default)
    {
        ParametresCentre centre = await parametres.ObtenirAsync(ct);
        centre.ModifierFraisInscription(Montant.Creer(commande.FraisInscription));
        await uniteDeTravail.SauvegarderAsync(ct);

        return new ParametresCentreDto(centre.FraisInscription.Valeur);
    }
}
