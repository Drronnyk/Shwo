using Shwo.Application.Abstractions;
using Shwo.Application.Plateforme;
using Shwo.Domain.Centres;
using Shwo.Domain.Plateforme;

namespace Shwo.Application.Tests.Fakes;

/// <summary>Les adresses déjà employées sur la plateforme, posées à la main par chaque test.</summary>
public sealed class FausseUniciteEmail(FauxServiceIdentite? identite = null) : IUniciteEmail
{
    public Dictionary<string, List<UsageEmail>> Usages { get; } = new(StringComparer.OrdinalIgnoreCase);

    public void Ajouter(string email, UsageEmail usage)
    {
        if (!Usages.TryGetValue(email, out List<UsageEmail>? liste))
        {
            Usages[email] = liste = [];
        }

        liste.Add(usage);
    }

    /// <summary>Les adresses posées à la main, plus celles des comptes du faux service d'identité, s'il est donné.</summary>
    public Task<IReadOnlyList<UsageEmail>> UsagesAsync(string email, CancellationToken ct)
    {
        List<UsageEmail> usages = Usages.TryGetValue(email.Trim(), out List<UsageEmail>? liste) ? [.. liste] : [];
        usages.AddRange((identite?.Comptes ?? [])
            .Where(c => string.Equals(c.Email, email.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(c => new UsageEmail(NatureUsageEmail.Compte, c.Id, c.CentreId ?? Guid.Empty, c.ApprenantId)));
        return Task.FromResult<IReadOnlyList<UsageEmail>>(usages);
    }
}

public sealed class FauxPlateformeDepot : IPlateformeDepot
{
    public List<Centre> Centres { get; } = [];

    /// <summary>Les sites et apprenants comptés par la vraie base, posés à la main.</summary>
    public Dictionary<Guid, (int Sites, int Apprenants)> Comptages { get; } = [];

    /// <summary>Le catalogue, pour nommer le forfait de chaque centre.</summary>
    public FauxForfaitDepot Forfaits { get; set; } = new();

    public async Task<IReadOnlyList<CentrePlateformeDto>> ListerCentresAsync(DateOnly aujourdHui, CancellationToken ct)
    {
        List<Forfait> forfaits = await Forfaits.ListerAsync(ct);
        return Centres
            .OrderBy(c => c.CreeLe)
            .Select(c =>
            {
                (int sites, int apprenants) = Comptages.GetValueOrDefault(c.Id);
                return new CentrePlateformeDto(
                    c.Id, c.Nom, c.Actif, c.CreeLe, sites, apprenants, AbonnementDto.Depuis(c.Abonnement, forfaits, aujourdHui));
            })
            .ToList();
    }

    public Task<Centre?> TrouverCentreAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Centres.SingleOrDefault(c => c.Id == id));

    public void AjouterCentre(Centre centre) => Centres.Add(centre);

    public Task<List<Centre>> ListerCentresFinissantAsync(DateOnly du, DateOnly au, CancellationToken ct) =>
        Task.FromResult(Centres.Where(c => c.Abonnement?.Fin >= du && c.Abonnement.Fin <= au).ToList());

    public Dictionary<Guid, List<string>> EmailsDirecteurs { get; } = [];

    public Task<IReadOnlyList<string>> ListerEmailsDirecteursAsync(Guid centreId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<string>>(EmailsDirecteurs.GetValueOrDefault(centreId) ?? []);

    public List<string> EmailsAdministrateurs { get; } = [];

    public Task<IReadOnlyList<string>> ListerEmailsAdministrateursAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<string>>(EmailsAdministrateurs);
}

public sealed class FauxCentreCourant(Guid? centreId) : ICentreCourant
{
    public Guid? CentreId { get; } = centreId;
}

public sealed class FauxCentreDepot : ICentreDepot
{
    public List<Centre> Centres { get; } = [];

    public Task<Centre?> TrouverAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Centres.SingleOrDefault(c => c.Id == id));

    public Task<AccesCentre?> TrouverAccesAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Centres.SingleOrDefault(c => c.Id == id) is Centre c ? new AccesCentre(c.Actif, c.Abonnement) : null);

    public Task<Abonnement?> TrouverAbonnementAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Centres.SingleOrDefault(c => c.Id == id)?.Abonnement);
}

public sealed class FauxForfaitDepot : IForfaitDepot
{
    /// <summary>Les forfaits qu'un centre porte, posés à la main.</summary>
    public HashSet<Guid> Utilises { get; } = [];

    public Task<bool> EstUtiliseAsync(Guid id, CancellationToken ct) => Task.FromResult(Utilises.Contains(id));

    private readonly List<Forfait> _forfaits = [];

    public Task<List<Forfait>> ListerAsync(CancellationToken ct) => Task.FromResult(_forfaits.OrderBy(f => f.Ordre).ToList());

    public void Ajouter(Forfait forfait) => _forfaits.Add(forfait);

    public void Supprimer(Forfait forfait) => _forfaits.Remove(forfait);
}

public sealed class FauxFactureDepot(FauxPlateformeDepot plateforme) : IFactureDepot
{
    private EmetteurFactures? _emetteur;

    public List<Facture> Factures { get; } = [];

    public Task<IReadOnlyList<FactureDeCentre>> ListerAsync(Guid? centreId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<FactureDeCentre>>(Factures
            .Where(f => centreId is null || f.CentreId == centreId)
            .OrderByDescending(f => f.Numero)
            .Select(f => new FactureDeCentre(f, plateforme.Centres.Single(c => c.Id == f.CentreId).Nom))
            .ToList());

    public Task<Facture?> TrouverAsync(Guid id, CancellationToken ct) => Task.FromResult(Factures.Find(f => f.Id == id));

    public Task<long> DernierNumeroAsync(CancellationToken ct) => Task.FromResult(Factures.Select(f => f.Numero).DefaultIfEmpty(0).Max());

    public void Ajouter(Facture facture) => Factures.Add(facture);

    public Task<EmetteurFactures?> TrouverEmetteurAsync(CancellationToken ct) => Task.FromResult(_emetteur);

    public void AjouterEmetteur(EmetteurFactures emetteur) => _emetteur = emetteur;
}

/// <summary>Garde ce qu'on lui demande d'imprimer.</summary>
public sealed class FauxGenerateurFacture : IGenerateurFacture
{
    public FactureImprimable? Derniere { get; private set; }

    public byte[] Pdf(FactureImprimable facture)
    {
        Derniere = facture;
        return [1];
    }
}

/// <summary>Un centre et son forfait, dont on choisit les limites et ce qui est déjà utilisé.</summary>
public sealed class FauxForfait : ICompteurUsage
{
    private readonly FauxCentreDepot _centres = new();
    private readonly FauxForfaitDepot _forfaits = new();

    public Centre Centre { get; }

    public UsageCentre Usage { get; set; } = new(0, 0, 0, 0);

    public LimitesDuForfait Limites { get; }

    /// <param name="limites">Null : le centre n'a pas d'abonnement.</param>
    public FauxForfait(LimitesForfait? limites, Centre? centre = null)
    {
        Centre = centre ?? Centre.Creer("Goethe Douala", DateTimeOffset.UnixEpoch);
        _centres.Centres.Add(Centre);
        if (limites is not null)
        {
            Forfait forfait = Forfait.Creer(new ReglagesForfait("Essentiel", "Pour démarrer", null, null, limites, "Support"), 1);
            _forfaits.Ajouter(forfait);
            Centre.Abonner(Abonnement.Creer(forfait.Id, new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 31)));
        }

        Limites = new LimitesDuForfait(_centres, _forfaits, this, new FauxCentreCourant(Centre.Id), TimeProvider.System);
    }

    /// <summary>Pour les tests que les forfaits ne concernent pas.</summary>
    public static LimitesDuForfait SansLimite() => new FauxForfait(null).Limites;

    public Task<UsageCentre> CompterAsync(Guid centreId, DateOnly aujourdHui, CancellationToken ct) => Task.FromResult(Usage);
}
