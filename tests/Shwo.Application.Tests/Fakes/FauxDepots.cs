using Shwo.Application.Abstractions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Application.Tests.Fakes;

// Faux dépôts en mémoire : ils remplacent la base de données dans les tests.
// Écrits à la main plutôt qu'avec une bibliothèque de mocks, pour voir exactement ce qu'ils font.

public sealed class FauxSiteDepot : ISiteDepot
{
    public List<Site> Sites { get; } = [];

    public Task<Site?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Sites.SingleOrDefault(s => s.Id == id));

    public Task<bool> NomExisteAsync(string nom, CancellationToken ct) =>
        Task.FromResult(Sites.Any(s => string.Equals(s.Nom, nom, StringComparison.OrdinalIgnoreCase)));

    public void Ajouter(Site site) => Sites.Add(site);
}

public sealed class FauxTarifDepot : ITarifDepot
{
    public List<Tarif> Tarifs { get; } = [];

    public Task<Tarif?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Tarifs.SingleOrDefault(t => t.Id == id));
}

public sealed class FauxApprenantDepot : IApprenantDepot
{
    public List<Apprenant> Apprenants { get; } = [];

    public Task<Apprenant?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Apprenants.SingleOrDefault(a => a.Id == id));

    public Task<bool> TelephoneExisteAsync(Telephone telephone, CancellationToken ct) =>
        Task.FromResult(Apprenants.Any(a => a.Telephone == telephone));

    public Task<IReadOnlyList<Apprenant>> RechercherAsync(string texte, Guid? siteId, int limite, CancellationToken ct)
    {
        string chiffres = new(texte.Where(char.IsAsciiDigit).ToArray());

        IReadOnlyList<Apprenant> trouves = Apprenants
            .Where(a => siteId is null || a.SiteId == siteId)
            .Where(a => chiffres.Length >= 3
                ? a.Telephone.Valeur.Contains(chiffres, StringComparison.Ordinal)
                : a.Nom.Contains(texte, StringComparison.OrdinalIgnoreCase)
                  || a.Prenom.Contains(texte, StringComparison.OrdinalIgnoreCase))
            .OrderBy(a => a.Nom)
            .ThenBy(a => a.Prenom)
            .Take(limite)
            .ToList();

        return Task.FromResult(trouves);
    }

    public void Ajouter(Apprenant apprenant) => Apprenants.Add(apprenant);
}

public sealed class FauxInscriptionDepot : IInscriptionDepot
{
    public List<Inscription> Inscriptions { get; } = [];

    public Task<Inscription?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Inscriptions.SingleOrDefault(i => i.Id == id));

    public void Ajouter(Inscription inscription) => Inscriptions.Add(inscription);
}

/// <summary>Compte les sauvegardes, pour vérifier qu'un échec ne sauvegarde rien.</summary>
public sealed class FausseUniteDeTravail : IUniteDeTravail
{
    public int NombreDeSauvegardes { get; private set; }

    public Task SauvegarderAsync(CancellationToken ct)
    {
        NombreDeSauvegardes++;
        return Task.CompletedTask;
    }
}
