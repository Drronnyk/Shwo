using Shwo.Application.Common;
using Shwo.Application.Abstractions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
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

    public Task<IReadOnlyList<Site>> ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Site>>(Sites.OrderBy(s => s.Nom).ToList());

    public void Ajouter(Site site) => Sites.Add(site);
}

public sealed class FauxLangueDepot : ILangueDepot
{
    public List<Langue> Langues { get; } = [];

    public Task<Langue?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Langues.SingleOrDefault(l => l.Id == id));

    public Task<bool> CodeExisteAsync(string code, CancellationToken ct) =>
        Task.FromResult(Langues.Any(l => l.Code == code));

    public Task<IReadOnlyList<Langue>> ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Langue>>(Langues.OrderBy(l => l.Nom).ToList());

    public void Ajouter(Langue langue) => Langues.Add(langue);
}

public sealed class FauxTarifDepot : ITarifDepot
{
    public List<Tarif> Tarifs { get; } = [];

    public Task<Tarif?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Tarifs.SingleOrDefault(t => t.Id == id));

    public Task<Tarif?> TrouverAsync(Guid langueId, Guid siteId, Niveau niveau, CancellationToken ct) =>
        Task.FromResult(Tarifs.SingleOrDefault(t => t.LangueId == langueId && t.SiteId == siteId && t.Niveau == niveau));

    public Task<bool> ExisteAsync(Guid langueId, Guid siteId, Niveau niveau, CancellationToken ct) =>
        Task.FromResult(Tarifs.Any(t => t.LangueId == langueId && t.SiteId == siteId && t.Niveau == niveau));

    public Task<IReadOnlyList<Tarif>> ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Tarif>>(Tarifs.ToList());

    public Task<IReadOnlyList<Tarif>> ListerParLangueAsync(Guid langueId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Tarif>>(Tarifs.Where(t => t.LangueId == langueId).ToList());

    public void Ajouter(Tarif tarif) => Tarifs.Add(tarif);

    public void Retirer(Tarif tarif) => Tarifs.Remove(tarif);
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
            .Where(a => !a.EstArchive)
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

    public Task<IReadOnlyList<Apprenant>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Apprenant>>(Apprenants.Where(a => !a.EstArchive && (siteId is null || a.SiteId == siteId)).ToList());

    public Task<IReadOnlyList<Apprenant>> ListerArchivesAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Apprenant>>(Apprenants.Where(a => a.EstArchive && (siteId is null || a.SiteId == siteId)).ToList());

    public Task<IReadOnlyList<Apprenant>> ListerParIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Apprenant>>(Apprenants.Where(a => ids.Contains(a.Id)).ToList());

    public void Ajouter(Apprenant apprenant) => Apprenants.Add(apprenant);
}

public sealed class FauxInscriptionDepot : IInscriptionDepot
{
    public List<Inscription> Inscriptions { get; } = [];

    public Task<Inscription?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Inscriptions.SingleOrDefault(i => i.Id == id));

    public Task<IReadOnlyList<Inscription>> ListerParApprenantAsync(Guid apprenantId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Inscription>>(Inscriptions.Where(i => i.ApprenantId == apprenantId).ToList());

    public Task<IReadOnlyList<Inscription>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Inscription>>(Inscriptions.Where(i => siteId is null || i.SiteId == siteId).ToList());

    public Task<IReadOnlyList<Inscription>> ListerParSessionAsync(Guid sessionId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Inscription>>(Inscriptions.Where(i => i.SessionId == sessionId).ToList());

    public Task<int> CompterPlacesPrisesAsync(Guid sessionId, CancellationToken ct) =>
        Task.FromResult(Inscriptions.Count(i => i.SessionId == sessionId && i.EstOuverte));

    public Task<IReadOnlyDictionary<Guid, int>> PlacesPrisesAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyDictionary<Guid, int>>(Inscriptions
            .Where(i => i.SessionId is not null && i.EstOuverte && (siteId is null || i.SiteId == siteId))
            .GroupBy(i => i.SessionId!.Value)
            .ToDictionary(g => g.Key, g => g.Count()));

    public void Ajouter(Inscription inscription) => Inscriptions.Add(inscription);
}

/// <summary>Compte les sauvegardes, pour vérifier qu'un échec ne sauvegarde rien.</summary>
public sealed class FauxMembrePersonnelDepot : IMembrePersonnelDepot
{
    public List<MembrePersonnel> Membres { get; } = [];

    public Task<MembrePersonnel?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Membres.FirstOrDefault(m => m.Id == id));

    public Task<IReadOnlyList<MembrePersonnel>> ListerParSiteAsync(Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MembrePersonnel>>(
            Membres.Where(m => siteId is null || m.SiteId is null || m.SiteId == siteId).ToList());

    public void Ajouter(MembrePersonnel membre) => Membres.Add(membre);
}

public sealed class FausseUniteDeTravail : IUniteDeTravail
{
    public int NombreDeSauvegardes { get; private set; }

    /// <summary>Les transactions ouvertes, et celles annulées (résultat en échec) : la vraie base les défait.</summary>
    public int Transactions { get; private set; }

    public int TransactionsAnnulees { get; private set; }

    public Task SauvegarderAsync(CancellationToken ct)
    {
        NombreDeSauvegardes++;
        return Task.CompletedTask;
    }

    public async Task<Resultat<T>> EnTransactionAsync<T>(Func<Task<Resultat<T>>> travail, CancellationToken ct)
    {
        Transactions++;
        Resultat<T> resultat = await travail();
        if (!resultat.EstSucces)
        {
            TransactionsAnnulees++;
        }

        return resultat;
    }
}

public sealed class FauxDocumentDepot : IDocumentDepot
{
    public List<Shwo.Domain.Documents.Document> Documents { get; } = [];

    public Task<Shwo.Domain.Documents.Document?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Documents.SingleOrDefault(d => d.Id == id));

    public Task<IReadOnlyList<Shwo.Domain.Documents.Document>> ListerAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Shwo.Domain.Documents.Document>>(Documents.ToList());

    public Task<bool> TitreExisteAsync(string titre, Guid? sauf, CancellationToken ct) =>
        Task.FromResult(Documents.Any(d => d.Id != sauf && string.Equals(d.Titre, titre.Trim(), StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<Shwo.Domain.Documents.MouvementStock>> ListerMouvementsAsync(
        Guid documentId, Guid? siteId, int limite, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Shwo.Domain.Documents.MouvementStock>>(Documents
            .Single(d => d.Id == documentId).Mouvements
            .Where(m => siteId is null || m.SiteId == siteId)
            .OrderByDescending(m => m.Le)
            .Take(limite)
            .ToList());

    public List<Shwo.Application.Documents.SortiesSiteDto> Sorties { get; } = [];

    public Task<IReadOnlyList<Shwo.Application.Documents.SortiesSiteDto>> CompterSortiesAsync(Guid documentId, Guid? siteId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<Shwo.Application.Documents.SortiesSiteDto>>(Sorties.Where(s => siteId is null || s.SiteId == siteId).ToList());

    public void Ajouter(Shwo.Domain.Documents.Document document) => Documents.Add(document);
}

public sealed class FauxPhotoDepot : IPhotoDepot
{
    public List<Shwo.Domain.Images.Photo> Photos { get; } = [];

    public Task<Shwo.Domain.Images.Photo?> TrouverAsync(Guid sujetId, CancellationToken ct) =>
        Task.FromResult(Photos.SingleOrDefault(p => p.SujetId == sujetId));

    public void Ajouter(Shwo.Domain.Images.Photo photo) => Photos.Add(photo);

    public void Retirer(Shwo.Domain.Images.Photo photo) => Photos.Remove(photo);
}
