using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Application.Securite;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;
using Shwo.Infrastructure.Identite;

namespace Shwo.Infrastructure.Persistance.Depots;

// Les deux seuls endroits qui lisent par-dessus le filtre de centre (IgnoreQueryFilters).
// Ils ne renvoient jamais le contenu d'un autre centre : des comptages, ou le simple fait qu'une adresse est prise.

/// <summary>
/// Les centres vus par l'administrateur de la plateforme : leur état et leur taille, comptés dans tous les centres.
/// </summary>
internal sealed class PlateformeDepot(ShwoDbContext db) : IPlateformeDepot
{
    public async Task<IReadOnlyList<CentrePlateformeDto>> ListerCentresAsync(DateOnly aujourdHui, CancellationToken ct)
    {
        // Deux comptages groupés par centre, le catalogue, les invitations en attente, puis la liste : cinq requêtes, quel que soit le nombre de centres.
        Dictionary<Guid, int> sites = await db.Sites.IgnoreQueryFilters()
            .GroupBy(s => EF.Property<Guid>(s, ShwoDbContext.ColonneCentre))
            .Select(g => new { CentreId = g.Key, Nombre = g.Count() })
            .ToDictionaryAsync(g => g.CentreId, g => g.Nombre, ct);

        Dictionary<Guid, int> apprenants = await db.Apprenants.IgnoreQueryFilters()
            .Where(a => !a.EstClient)
            .GroupBy(a => EF.Property<Guid>(a, ShwoDbContext.ColonneCentre))
            .Select(g => new { CentreId = g.Key, Nombre = g.Count() })
            .ToDictionaryAsync(g => g.CentreId, g => g.Nombre, ct);

        List<Forfait> forfaits = await db.Forfaits.AsNoTracking().ToListAsync(ct);

        Dictionary<Guid, InvitationDirecteurDto> invitations = (await ServiceIdentite.DirecteursInvites(db.Users.AsNoTracking())
                .Select(u => new { u.CentreId, Invitation = new InvitationDirecteurDto(u.Email!, u.InvitationEnvoyeeLe, u.InvitationExpireLe) })
                .ToListAsync(ct))
            .GroupBy(i => i.CentreId)
            .ToDictionary(g => g.Key, g => g.First().Invitation);

        // Une projection : les logos (dans leur propre table) ne sont pas lus.
        var centres = await db.Centres.AsNoTracking()
            .OrderBy(c => c.CreeLe).ThenBy(c => c.Nom)
            .Select(c => new { c.Id, c.Nom, c.Actif, c.CreeLe, c.Abonnement })
            .ToListAsync(ct);

        return centres
            .Select(c => new CentrePlateformeDto(
                c.Id, c.Nom, c.Actif, c.CreeLe, sites.GetValueOrDefault(c.Id), apprenants.GetValueOrDefault(c.Id),
                AbonnementDto.Depuis(c.Abonnement, forfaits, aujourdHui), invitations.GetValueOrDefault(c.Id)))
            .ToList();
    }

    public Task<Centre?> TrouverCentreAsync(Guid id, CancellationToken ct) =>
        db.Centres.SingleOrDefaultAsync(c => c.Id == id, ct);

    public void AjouterCentre(Centre centre) => db.Centres.Add(centre);

    public Task<List<Centre>> ListerCentresFinissantAsync(DateOnly du, DateOnly au, CancellationToken ct) =>
        db.Centres
            .Where(c => c.Abonnement != null && c.Abonnement.Fin >= du && c.Abonnement.Fin <= au)
            .OrderBy(c => c.CreeLe)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> ListerEmailsDirecteursAsync(Guid centreId, CancellationToken ct) =>
        await (
            from u in db.Users.AsNoTracking()
            join attribution in db.UserRoles on u.Id equals attribution.UserId
            join role in db.Roles on attribution.RoleId equals role.Id
            where u.CentreId == centreId && u.Actif && u.Email != null && role.Name == Roles.Directeur
            orderby u.Email
            select u.Email).ToListAsync(ct);

    public async Task<IReadOnlyList<string>> ListerEmailsAdministrateursAsync(CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.EstAdministrateurPlateforme && u.Actif && u.Email != null)
            .OrderBy(u => u.Email)
            .Select(u => u.Email!)
            .ToListAsync(ct);
}

/// <summary>
/// Cherche une adresse e-mail dans toute la plateforme : apprenants et membres du personnel de tous les centres,
/// et tous les comptes. Les fiches sont rangées en minuscules par le domaine ; Identity garde la forme normalisée
/// (majuscules) dans NormalizedEmail.
/// </summary>
internal sealed class UniciteEmail(ShwoDbContext db) : IUniciteEmail
{
    public async Task<IReadOnlyList<UsageEmail>> UsagesAsync(string email, CancellationToken ct)
    {
        string adresse = email.Trim().ToLowerInvariant();
        string normalisee = adresse.ToUpperInvariant();

        List<UsageEmail> usages = await db.Apprenants.IgnoreQueryFilters()
            .Where(a => a.Email == adresse)
            .Select(a => new UsageEmail(NatureUsageEmail.Apprenant, a.Id, EF.Property<Guid>(a, ShwoDbContext.ColonneCentre), null))
            .ToListAsync(ct);

        usages.AddRange(await db.MembresPersonnel.IgnoreQueryFilters()
            .Where(m => m.Email == adresse)
            .Select(m => new UsageEmail(NatureUsageEmail.MembrePersonnel, m.Id, EF.Property<Guid>(m, ShwoDbContext.ColonneCentre), null))
            .ToListAsync(ct));

        // Les comptes n'ont pas de filtre de centre : IgnoreQueryFilters n'y change rien, mais dit l'intention.
        usages.AddRange(await db.Users.IgnoreQueryFilters()
            .Where(u => u.NormalizedEmail == normalisee)
            .Select(u => new UsageEmail(NatureUsageEmail.Compte, u.Id, u.CentreId, u.ApprenantId))
            .ToListAsync(ct));

        return usages;
    }
}

/// <summary>Le centre de la personne connectée. La table des centres n'a pas de filtre : l'Application passe l'identifiant du jeton.</summary>
internal sealed class CentreDepot(ShwoDbContext db) : ICentreDepot
{
    public Task<Centre?> TrouverAsync(Guid id, CancellationToken ct) =>
        db.Centres.SingleOrDefaultAsync(c => c.Id == id, ct);

    public async Task<AccesCentre?> TrouverAccesAsync(Guid id, CancellationToken ct)
    {
        var acces = await db.Centres.AsNoTracking().Where(c => c.Id == id).Select(c => new { c.Actif, c.Abonnement }).SingleOrDefaultAsync(ct);
        return acces is null ? null : new AccesCentre(acces.Actif, acces.Abonnement);
    }

    public Task<Abonnement?> TrouverAbonnementAsync(Guid id, CancellationToken ct) =>
        db.Centres.AsNoTracking().Where(c => c.Id == id).Select(c => c.Abonnement).SingleOrDefaultAsync(ct);
}

/// <summary>Compte ce que le centre utilise de son forfait. Le centre est nommé dans chaque requête, comptes compris.</summary>
internal sealed class CompteurUsage(ShwoDbContext db) : ICompteurUsage
{
    public async Task<UsageCentre> CompterAsync(Guid centreId, DateOnly aujourdHui, CancellationToken ct)
    {
        Centre centre = await db.Centres.AsNoTracking().SingleAsync(c => c.Id == centreId, ct);
        return new UsageCentre(
            await db.Apprenants.CountAsync(a => EF.Property<Guid>(a, ShwoDbContext.ColonneCentre) == centreId && a.ArchiveLe == null && !a.EstClient, ct),
            await db.Users.CountAsync(u => u.CentreId == centreId && u.Actif && u.ApprenantId == null, ct),
            await db.Sites.CountAsync(s => EF.Property<Guid>(s, ShwoDbContext.ColonneCentre) == centreId && s.Actif, ct),
            centre.EmailsEnvoyesEn(aujourdHui));
    }
}
