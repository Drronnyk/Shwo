using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Personnel;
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

    public async Task<IReadOnlyList<Site>> ListerAsync(CancellationToken ct) =>
        await db.Sites.AsNoTracking().OrderBy(s => s.Nom).ToListAsync(ct);

    public void Ajouter(Site site) => db.Sites.Add(site);
}

internal sealed class LangueDepot(ShwoDbContext db) : ILangueDepot
{
    public Task<Langue?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Langues.SingleOrDefaultAsync(l => l.Id == id, ct);

    // Le code est déjà normalisé en minuscules par le domaine.
    public Task<bool> CodeExisteAsync(string code, CancellationToken ct) =>
        db.Langues.AnyAsync(l => l.Code == code, ct);

    public async Task<IReadOnlyList<Langue>> ListerAsync(CancellationToken ct) =>
        await db.Langues.AsNoTracking().OrderBy(l => l.Nom).ToListAsync(ct);

    public void Ajouter(Langue langue) => db.Langues.Add(langue);
}

internal sealed class TarifDepot(ShwoDbContext db) : ITarifDepot
{
    public Task<Tarif?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Tarifs.SingleOrDefaultAsync(t => t.Id == id, ct);

    public Task<Tarif?> TrouverAsync(Guid langueId, Guid siteId, Niveau niveau, CancellationToken ct) =>
        db.Tarifs.SingleOrDefaultAsync(t => t.LangueId == langueId && t.SiteId == siteId && t.Niveau == niveau, ct);

    public Task<bool> ExisteAsync(Guid langueId, Guid siteId, Niveau niveau, CancellationToken ct) =>
        db.Tarifs.AnyAsync(t => t.LangueId == langueId && t.SiteId == siteId && t.Niveau == niveau, ct);

    public async Task<IReadOnlyList<Tarif>> ListerAsync(CancellationToken ct) =>
        await db.Tarifs.AsNoTracking().OrderBy(t => t.LangueId).ThenBy(t => t.SiteId).ThenBy(t => t.Niveau).ToListAsync(ct);

    // Suivie (sans AsNoTracking) : la grille est modifiée puis sauvegardée par l'unité de travail.
    public async Task<IReadOnlyList<Tarif>> ListerParLangueAsync(Guid langueId, CancellationToken ct) =>
        await db.Tarifs.Where(t => t.LangueId == langueId).ToListAsync(ct);

    public void Ajouter(Tarif tarif) => db.Tarifs.Add(tarif);

    public void Retirer(Tarif tarif) => db.Tarifs.Remove(tarif);
}

internal sealed class ParametresCentreDepot(ShwoDbContext db) : IParametresCentreDepot
{
    // Une seule ligne. Si la base n'en a pas encore, on la crée : elle sera enregistrée à la prochaine sauvegarde.
    public async Task<ParametresCentre> ObtenirAsync(CancellationToken ct)
    {
        ParametresCentre? parametres = await db.ParametresCentre.FirstOrDefaultAsync(ct);
        if (parametres is null)
        {
            parametres = ParametresCentre.Creer();
            db.ParametresCentre.Add(parametres);
        }

        return parametres;
    }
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

        IQueryable<Apprenant> requete = db.Apprenants.AsNoTracking().Where(a => a.ArchiveLe == null);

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

    // La liste d'un site, en lecture seule, déjà triée : le filtre sur SiteId profite de l'index du site.
    public async Task<IReadOnlyList<Apprenant>> ListerParSiteAsync(Guid? siteId, CancellationToken ct)
    {
        IQueryable<Apprenant> requete = db.Apprenants.AsNoTracking().Where(a => a.ArchiveLe == null);
        if (siteId is not null)
        {
            requete = requete.Where(a => a.SiteId == siteId);
        }

        return await requete.OrderBy(a => a.Nom).ThenBy(a => a.Prenom).ToListAsync(ct);
    }

    // Une seule requête « WHERE id = ANY(@ids) » plutôt qu'une par apprenant.
    public async Task<IReadOnlyList<Apprenant>> ListerParIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct) =>
        await db.Apprenants.AsNoTracking().Where(a => ids.Contains(a.Id)).ToListAsync(ct);

    public void Ajouter(Apprenant apprenant) => db.Apprenants.Add(apprenant);
}

internal sealed class InscriptionDepot(ShwoDbContext db) : IInscriptionDepot
{
    // Les échéances et paiements sont chargés automatiquement (AutoInclude) : l'agrégat arrive complet.
    public Task<Inscription?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Inscriptions.SingleOrDefaultAsync(i => i.Id == id, ct);

    // Sans AsNoTracking, cette fois : les mensualités ajoutées doivent être vues par SaveChanges.
    // L'index (SiteId, Statut) ne sert pas ici ; le volume d'un centre de langues reste modeste.
    public async Task<IReadOnlyList<Inscription>> ListerActivesAsync(CancellationToken ct) =>
        await db.Inscriptions.Where(i => i.Statut == StatutInscription.Active).ToListAsync(ct);

    // Lecture seule : AsNoTracking évite que GenererEcheancesJusquAu, appelé pour l'affichage,
    // soit pris pour une modification à sauvegarder.
    public async Task<IReadOnlyList<Inscription>> ListerParApprenantAsync(Guid apprenantId, CancellationToken ct) =>
        await db.Inscriptions.AsNoTracking().Where(i => i.ApprenantId == apprenantId).ToListAsync(ct);

    // Lecture seule, comme ci-dessus. Le filtre sur SiteId profite de l'index (SiteId, Statut).
    public async Task<IReadOnlyList<Inscription>> ListerParSiteAsync(Guid? siteId, CancellationToken ct)
    {
        IQueryable<Inscription> requete = db.Inscriptions.AsNoTracking();
        if (siteId is not null)
        {
            requete = requete.Where(i => i.SiteId == siteId);
        }

        return await requete.ToListAsync(ct);
    }

    public void Ajouter(Inscription inscription) => db.Inscriptions.Add(inscription);
}

internal sealed class MembrePersonnelDepot(ShwoDbContext db) : IMembrePersonnelDepot
{
    public Task<MembrePersonnel?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.MembresPersonnel.SingleOrDefaultAsync(m => m.Id == id, ct);

    // Les directeurs n'ont pas de site : ils figurent dans la liste de chaque site.
    public async Task<IReadOnlyList<MembrePersonnel>> ListerParSiteAsync(Guid? siteId, CancellationToken ct)
    {
        IQueryable<MembrePersonnel> requete = db.MembresPersonnel.AsNoTracking();
        if (siteId is not null)
        {
            requete = requete.Where(m => m.SiteId == siteId || m.SiteId == null);
        }

        return await requete.OrderBy(m => m.Nom).ThenBy(m => m.Prenom).ToListAsync(ct);
    }

    public void Ajouter(MembrePersonnel membre) => db.MembresPersonnel.Add(membre);
}
