using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

namespace Shwo.Infrastructure.Persistance.Depots;

// Les implémentations EF Core des interfaces définies dans l'Application.
// Ajouter() ne touche pas la base : c'est IUniteDeTravail.SauvegarderAsync qui enregistre tout.

internal sealed class SiteDepot(ShwoDbContext db) : ISiteDepot
{
    public Task<Site?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Sites.SingleOrDefaultAsync(s => s.Id == id, ct);

    // Comparaison sans tenir compte des majuscules, comme le faux dépôt des tests (J5).
    public Task<bool> NomExisteAsync(string nom, CancellationToken ct) =>
        db.Sites.AnyAsync(s => s.Nom.ToLower() == nom.Trim().ToLower(), ct);

    public void Ajouter(Site site) => db.Sites.Add(site);
}

internal sealed class TarifDepot(ShwoDbContext db) : ITarifDepot
{
    public Task<Tarif?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Tarifs.SingleOrDefaultAsync(t => t.Id == id, ct);
}

internal sealed class ApprenantDepot(ShwoDbContext db) : IApprenantDepot
{
    public Task<Apprenant?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Apprenants.SingleOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> TelephoneExisteAsync(Telephone telephone, CancellationToken ct) =>
        db.Apprenants.AnyAsync(a => a.Telephone == telephone, ct);

    public async Task<IReadOnlyList<Apprenant>> RechercherAsync(string texte, Guid? siteId, int limite, CancellationToken ct)
    {
        // ILIKE : recherche PostgreSQL sans tenir compte des majuscules. Les % et _ tapés sont échappés.
        string motif = $"%{texte.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_")}%";

        // Pour le téléphone, on compare les chiffres seuls : « 677 12 » doit trouver « +237677123456 ».
        string chiffres = new(texte.Where(char.IsAsciiDigit).ToArray());

        IQueryable<Apprenant> requete = db.Apprenants.AsNoTracking();

        if (siteId is not null)
        {
            requete = requete.Where(a => a.SiteId == siteId);
        }

        requete = chiffres.Length >= 3
            ? requete.Where(a => ((string)(object)a.Telephone).Contains(chiffres))
            : requete.Where(a => EF.Functions.ILike(a.Nom, motif) || EF.Functions.ILike(a.Prenom, motif));

        return await requete
            .OrderBy(a => a.Nom)
            .ThenBy(a => a.Prenom)
            .Take(limite)
            .ToListAsync(ct);
    }

    public void Ajouter(Apprenant apprenant) => db.Apprenants.Add(apprenant);
}

internal sealed class InscriptionDepot(ShwoDbContext db) : IInscriptionDepot
{
    // Les échéances et paiements sont chargés automatiquement (AutoInclude) : l'agrégat arrive complet.
    public Task<Inscription?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Inscriptions.SingleOrDefaultAsync(i => i.Id == id, ct);

    public void Ajouter(Inscription inscription) => db.Inscriptions.Add(inscription);
}
