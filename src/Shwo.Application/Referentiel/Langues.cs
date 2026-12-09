using Shwo.Application.Abstractions;
using Shwo.Application.Common;
using Shwo.Domain.Referentiel;

namespace Shwo.Application.Referentiel;

public sealed record LangueDto(Guid Id, string Nom, string Code);

public sealed record CreerLangueCommande(string Nom, string Code);

/// <summary>
/// US-02 : le directeur ajoute une langue enseignée. Deux langues ne peuvent pas avoir le même code.
/// </summary>
public sealed class CreerLangue(ILangueDepot langues, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<Guid>> ExecuterAsync(CreerLangueCommande commande, CancellationToken ct = default)
    {
        Langue langue = Langue.Creer(commande.Nom, commande.Code);

        if (await langues.CodeExisteAsync(langue.Code, ct))
        {
            return Erreur.Conflit($"Une langue avec le code « {langue.Code} » existe déjà.");
        }

        langues.Ajouter(langue);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<Guid>.Succes(langue.Id);
    }
}

public sealed record RenommerLangueCommande(Guid LangueId, string Nom);

/// <summary>
/// US-02 : le directeur corrige le nom d'une langue. Le code ISO ne change pas.
/// </summary>
public sealed class RenommerLangue(ILangueDepot langues, IUniteDeTravail uniteDeTravail)
{
    public async Task<Resultat<LangueDto>> ExecuterAsync(RenommerLangueCommande commande, CancellationToken ct = default)
    {
        Langue? langue = await langues.TrouverAsync(commande.LangueId, ct);
        if (langue is null)
        {
            return Erreur.Introuvable("La langue");
        }

        langue.Renommer(commande.Nom);
        await uniteDeTravail.SauvegarderAsync(ct);

        return Resultat<LangueDto>.Succes(new LangueDto(langue.Id, langue.Nom, langue.Code));
    }
}

public sealed class ListerLangues(ILangueDepot langues)
{
    public async Task<IReadOnlyList<LangueDto>> ExecuterAsync(CancellationToken ct = default) =>
        (await langues.ListerAsync(ct)).Select(l => new LangueDto(l.Id, l.Nom, l.Code)).ToList();
}
