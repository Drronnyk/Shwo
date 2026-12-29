using Shwo.Application.Abstractions;
using Shwo.Domain.Ventes;

namespace Shwo.Application.Tests.Fakes;

public sealed class FauxVenteComptoirDepot : IVenteComptoirDepot
{
    public List<VenteComptoir> Ventes { get; } = [];

    public Task<VenteComptoir?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Ventes.SingleOrDefault(v => v.Id == id));

    public Task<IReadOnlyList<VenteComptoir>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<VenteComptoir>>(Ventes.Where(v => siteId is null || v.SiteId == siteId).ToList());

    public void Ajouter(VenteComptoir vente) => Ventes.Add(vente);
}

public sealed class FauxReferencePaiementDepot(FauxInscriptionDepot inscriptions, FauxVenteComptoirDepot? comptoir = null) : IReferencePaiementDepot
{
    public Task<IReadOnlyList<OperationEnregistree>> TrouverAsync(string reference, CancellationToken ct)
    {
        bool Meme(string? autre) => string.Equals(autre, reference, StringComparison.OrdinalIgnoreCase);
        return Task.FromResult<IReadOnlyList<OperationEnregistree>>(
        [
            .. inscriptions.Inscriptions.SelectMany(i => i.Paiements.Where(p => !p.EstAnnule && Meme(p.Reference))
                .Select(p => new OperationEnregistree(p.NumeroRecu, i.ApprenantId, true))),
            .. inscriptions.Inscriptions.SelectMany(i => i.Ventes.Where(v => !v.EstAnnulee && Meme(v.Reference))
                .Select(v => new OperationEnregistree(v.NumeroRecu, i.ApprenantId, false))),
            .. (comptoir?.Ventes ?? []).Where(v => !v.Vente.EstAnnulee && Meme(v.Vente.Reference))
                .Select(v => new OperationEnregistree(v.Vente.NumeroRecu, v.ApprenantId, false)),
        ]);
    }
}
