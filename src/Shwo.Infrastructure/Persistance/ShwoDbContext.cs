using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Shwo.Application.Abstractions;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Calendrier;
using Shwo.Domain.Centres;
using Shwo.Domain.Documents;
using Shwo.Domain.Examens;
using Shwo.Domain.Images;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Journal;
using Shwo.Domain.Personnel;
using Shwo.Domain.Plateforme;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;
using Shwo.Domain.Ventes;
using Shwo.Infrastructure.Identite;

namespace Shwo.Infrastructure.Persistance;

/// <summary>
/// La session de travail avec la base PostgreSQL. Elle implémente aussi l'unité de travail :
/// SaveChangesAsync enregistre toutes les modifications d'un cas d'usage dans une seule transaction.
/// Elle hérite d'IdentityDbContext : les comptes utilisateurs vivent dans la même base.
/// </summary>
/// <remarks>
/// Plusieurs centres de langues partagent la base. Chaque ligne d'une table de centre porte une colonne
/// cachée « CentreId » : posée à l'enregistrement d'après le centre de la personne connectée, et ajoutée
/// en filtre à chaque requête. Les entités du domaine et les cas d'usage n'en savent rien.
/// </remarks>
public sealed class ShwoDbContext(
    DbContextOptions<ShwoDbContext> options,
    ICentreCourant? centreCourant = null,
    IAuteurCourant? auteurCourant = null,
    TimeProvider? horloge = null)
    : IdentityDbContext<Utilisateur, IdentityRole<Guid>, Guid>(options), IUniteDeTravail
{
    /// <summary>Le nom de la colonne cachée qui rattache une ligne à son centre.</summary>
    public const string ColonneCentre = "CentreId";

    /// <summary>
    /// Les tables qui appartiennent à un centre. Les tables détenues (niveaux d'une langue…) suivent leur propriétaire.
    /// Les comptes (Utilisateur) ont leur propre colonne CentreId, sans filtre : la connexion cherche l'e-mail partout.
    /// </summary>
    internal static readonly Type[] TablesDeCentre =
    [
        typeof(Site), typeof(Langue), typeof(Tarif), typeof(Apprenant),
        typeof(Inscription), typeof(Echeance), typeof(Paiement), typeof(MembrePersonnel),
        typeof(Document), typeof(StockDocument), typeof(MouvementStock), typeof(VenteDocument), typeof(LivreCompris),
        typeof(Session), typeof(Creneau), typeof(Examen), typeof(Photo),
        typeof(JourFerme), typeof(EntreeJournal), typeof(VenteComptoir),
    ];

    /// <summary>
    /// Lu à chaque requête SQL, pas une fois pour toutes : dans une requête HTTP, le DbContext peut naître
    /// avant que le jeton soit lu. Null : aucun filtre (connexion, démarrage, migrations).
    /// </summary>
    private Guid? CentreFiltre => centreCourant?.CentreId;

    /// <summary>Les comptes créés pendant cette requête, dont le rôle s'enregistre juste après.</summary>
    private readonly HashSet<Guid> _comptesCrees = [];

    /// <summary>Les centres de langues clients de Shwo (les tenants).</summary>
    public DbSet<Centre> Centres => Set<Centre>();

    /// <summary>Les abonnements à Shwo : communs à la plateforme, donc sans centre ni filtre.</summary>
    public DbSet<Forfait> Forfaits => Set<Forfait>();

    /// <summary>Sans filtre de centre, comme les forfaits : voir IFactureDepot.</summary>
    public DbSet<Facture> Factures => Set<Facture>();

    public DbSet<EmetteurFactures> EmetteursFactures => Set<EmetteurFactures>();

    public DbSet<Site> Sites => Set<Site>();

    public DbSet<Langue> Langues => Set<Langue>();

    public DbSet<Tarif> Tarifs => Set<Tarif>();


    public DbSet<Apprenant> Apprenants => Set<Apprenant>();

    public DbSet<Inscription> Inscriptions => Set<Inscription>();

    public DbSet<MembrePersonnel> MembresPersonnel => Set<MembrePersonnel>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<Creneau> Creneaux => Set<Creneau>();

    public DbSet<JourFerme> JoursFermes => Set<JourFerme>();

    public DbSet<EntreeJournal> Journal => Set<EntreeJournal>();

    public DbSet<Examen> Examens => Set<Examen>();

    public DbSet<Photo> Photos => Set<Photo>();


    public DbSet<VenteComptoir> VentesComptoir => Set<VenteComptoir>();

    public Task SauvegarderAsync(CancellationToken ct) => SaveChangesAsync(ct);

    /// <summary>
    /// Une transaction PostgreSQL autour d'un travail qui enregistre en plusieurs fois : les comptes d'Identity
    /// (UserManager) passent par ce même DbContext, ils sont donc dans la transaction. Un échec défait tout.
    /// </summary>
    public async Task<Application.Common.Resultat<T>> EnTransactionAsync<T>(
        Func<Task<Application.Common.Resultat<T>>> travail, CancellationToken ct)
    {
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await Database.BeginTransactionAsync(ct);
        Application.Common.Resultat<T> resultat = await travail();
        if (resultat.EstSucces)
        {
            await transaction.CommitAsync(ct);
        }
        else
        {
            await transaction.RollbackAsync(ct);
            // Les entités ajoutées restent suivies par le DbContext : on les oublie, la base ne les a pas gardées.
            ChangeTracker.Clear();
        }

        return resultat;
    }

    /// <summary>Shwo n'enregistre qu'en asynchrone : la version synchrone est fermée pour ne pas contourner la numérotation.</summary>
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("Utilisez SaveChangesAsync.");

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        EtiqueterLesNouvellesLignes();

        // Les paiements et les ventes de documents ont chacun leur reçu, numérotés avec le même compteur du centre.
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry> aNumeroter = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added
                && e.Entity is Paiement { NumeroRecu: 0 } or VenteDocument { NumeroRecu: 0 })
            .OrderBy(e => e.Entity is Paiement ? 0 : 1)
            .ToList();
        if (aNumeroter.Count == 0)
        {
            return await EnregistrerAvecJournalAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        string? encaissePar = await NomAuteurAsync(cancellationToken);
        aNumeroter.ForEach(e => e.Property(nameof(Paiement.EncaissePar)).CurrentValue = encaissePar);

        // Le compteur du centre et le paiement s'enregistrent ensemble : si le paiement échoue, le numéro n'est pas
        // perdu. Le verrou posé par l'UPDATE sur la ligne du centre fait attendre un second guichet : pas de doublon.
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction? transaction =
            Database.CurrentTransaction is null ? await Database.BeginTransactionAsync(cancellationToken) : null;

        foreach (Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entree in aNumeroter)
        {
            Guid centreId = (Guid)entree.Property(ColonneCentre).CurrentValue!;
            List<long> numero = await Database
                .SqlQuery<long>($"""
                    UPDATE centres SET "DernierNumeroRecu" = "DernierNumeroRecu" + 1
                    WHERE "Id" = {centreId}
                    RETURNING "DernierNumeroRecu" AS "Value"
                    """)
                .ToListAsync(cancellationToken);
            entree.Property(nameof(Paiement.NumeroRecu)).CurrentValue = numero.Single();
        }

        int lignes = await EnregistrerAvecJournalAsync(acceptAllChangesOnSuccess, cancellationToken);
        if (transaction is not null)
        {
            await transaction.CommitAsync(cancellationToken);
        }

        return lignes;
    }

    /// <summary>« Aïcha Mbarga », ou l'adresse du compte s'il n'a pas de nom. Null sans personne connectée.</summary>
    private async Task<string?> NomAuteurAsync(CancellationToken ct)
    {
        Utilisateur? compte = auteurCourant?.Id is Guid id ? await Users.FindAsync([id], ct) : null;
        string nom = $"{compte?.Prenom} {compte?.Nom}".Trim();
        return nom.Length > 0 ? nom : auteurCourant?.Email;
    }

    /// <summary>
    /// Ajoute au même enregistrement les lignes du journal d'activité qui racontent ce qui change. Appelé après la
    /// numérotation : la ligne d'un paiement cite son reçu.
    /// </summary>
    private async Task<int> EnregistrerAvecJournalAsync(bool acceptAllChangesOnSuccess, CancellationToken ct)
    {
        RedacteurJournal redacteur = new(this, auteurCourant, (horloge ?? TimeProvider.System).GetUtcNow(), _comptesCrees);
        List<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<EntreeJournal>> ajoutees = [];
        foreach ((Guid centreId, EntreeJournal entree) in await redacteur.RedigerAsync(ct))
        {
            // Le centre de ce qui change, pas celui de la personne : l'administrateur de la plateforme agit chez les autres.
            Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<EntreeJournal> ligne = Journal.Add(entree);
            ligne.Property(ColonneCentre).CurrentValue = centreId;
            ajoutees.Add(ligne);
        }

        try
        {
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, ct);
        }
        catch
        {
            // L'action a échoué : si l'appelant réessaie, la ligne sera rédigée de nouveau.
            ajoutees.ForEach(l => l.State = EntityState.Detached);
            throw;
        }
    }

    /// <summary>
    /// Pose le centre courant sur chaque nouvelle ligne d'une table de centre. Sans centre courant,
    /// l'enregistrement est refusé : une ligne sans centre serait invisible pour tout le monde, ou pire.
    /// </summary>
    private void EtiqueterLesNouvellesLignes()
    {
        foreach (Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry entree in ChangeTracker.Entries())
        {
            if (entree.State != EntityState.Added || !TablesDeCentre.Contains(entree.Metadata.ClrType))
            {
                continue;
            }

            Microsoft.EntityFrameworkCore.ChangeTracking.PropertyEntry centre = entree.Property(ColonneCentre);
            if ((Guid)centre.CurrentValue! != Guid.Empty)
            {
                continue;
            }

            centre.CurrentValue = CentreFiltre
                ?? throw new InvalidOperationException(
                    $"Impossible d'enregistrer {entree.Metadata.ClrType.Name} : aucun centre de langues n'est connu pour cette requête.");
        }
    }

    /// <summary>La colonne cachée des centres qui retient le dernier numéro de reçu attribué.</summary>
    public const string ColonneDernierNumeroRecu = "DernierNumeroRecu";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Crée d'abord les tables d'Identity (comptes, rôles…), puis on les renomme à notre façon.
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<Utilisateur>().ToTable("utilisateurs");
        modelBuilder.Entity<IdentityRole<Guid>>().ToTable("roles");
        modelBuilder.Entity<IdentityUserRole<Guid>>().ToTable("utilisateurs_roles");
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("utilisateurs_revendications");
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("utilisateurs_connexions_externes");
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("utilisateurs_jetons");
        modelBuilder.Entity<IdentityRoleClaim<Guid>>().ToTable("roles_revendications");
        modelBuilder.Entity<Utilisateur>().HasOne<Site>().WithMany().HasForeignKey(u => u.SiteId).OnDelete(DeleteBehavior.Restrict);
        // Un apprenant a au plus un compte : l'index unique le garantit même si deux secrétaires cliquent en même temps.
        modelBuilder.Entity<Utilisateur>().HasOne<Apprenant>().WithMany().HasForeignKey(u => u.ApprenantId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Utilisateur>().HasIndex(u => u.ApprenantId).IsUnique();

        // Un compte Google n'ouvre qu'un seul compte Shwo.
        modelBuilder.Entity<Utilisateur>().Property(u => u.GoogleSujet).HasMaxLength(255);
        modelBuilder.Entity<Utilisateur>().HasIndex(u => u.GoogleSujet).IsUnique();

        // Un membre du personnel a au plus un compte, comme un apprenant.
        modelBuilder.Entity<Utilisateur>().HasOne<MembrePersonnel>().WithMany().HasForeignKey(u => u.MembrePersonnelId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Utilisateur>().HasIndex(u => u.MembrePersonnelId).IsUnique();

        modelBuilder.Entity<Utilisateur>().Property(u => u.Nom).HasMaxLength(Application.Securite.AccepterInvitation.LongueurMaxNom);
        modelBuilder.Entity<Utilisateur>().Property(u => u.Prenom).HasMaxLength(Application.Securite.AccepterInvitation.LongueurMaxNom);

        // L'empreinte SHA-256 en hexadécimal (64 caractères), cherchée à l'ouverture du lien d'invitation.
        modelBuilder.Entity<Utilisateur>().Property(u => u.InvitationEmpreinte).HasMaxLength(64);
        modelBuilder.Entity<Utilisateur>().HasIndex(u => u.InvitationEmpreinte).IsUnique();
        modelBuilder.Entity<Utilisateur>().Property(u => u.ReinitialisationEmpreinte).HasMaxLength(64);
        modelBuilder.Entity<Utilisateur>().HasIndex(u => u.ReinitialisationEmpreinte).IsUnique();

        // D'abord la colonne cachée du centre : les configurations peuvent s'en servir (index d'une langue).
        RattacherAuCentre<Site>(modelBuilder);
        RattacherAuCentre<Langue>(modelBuilder);
        RattacherAuCentre<Tarif>(modelBuilder);
        RattacherAuCentre<Apprenant>(modelBuilder);
        RattacherAuCentre<Inscription>(modelBuilder);
        RattacherAuCentre<Echeance>(modelBuilder);
        RattacherAuCentre<Paiement>(modelBuilder);
        RattacherAuCentre<MembrePersonnel>(modelBuilder);
        RattacherAuCentre<Document>(modelBuilder);
        RattacherAuCentre<StockDocument>(modelBuilder);
        RattacherAuCentre<MouvementStock>(modelBuilder);
        RattacherAuCentre<VenteDocument>(modelBuilder);
        RattacherAuCentre<LivreCompris>(modelBuilder);
        RattacherAuCentre<Session>(modelBuilder);
        RattacherAuCentre<Creneau>(modelBuilder);
        RattacherAuCentre<JourFerme>(modelBuilder);
        RattacherAuCentre<EntreeJournal>(modelBuilder);
        RattacherAuCentre<Examen>(modelBuilder);
        RattacherAuCentre<Photo>(modelBuilder);
        RattacherAuCentre<VenteComptoir>(modelBuilder);

        // Applique toutes les classes IEntityTypeConfiguration de ce projet (dossier Configurations).
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShwoDbContext).Assembly);

        modelBuilder.Entity<Utilisateur>().HasOne<Centre>().WithMany().HasForeignKey(u => u.CentreId).OnDelete(DeleteBehavior.Restrict);
    }

    /// <summary>
    /// La colonne cachée CentreId (obligatoire, liée à la table des centres, indexée) et le filtre :
    /// une requête ne renvoie que les lignes du centre courant, quand il est connu.
    /// </summary>
    private void RattacherAuCentre<T>(ModelBuilder modelBuilder)
        where T : class
    {
        modelBuilder.Entity<T>().Property<Guid>(ColonneCentre).IsRequired();
        modelBuilder.Entity<T>().HasOne<Centre>().WithMany().HasForeignKey(ColonneCentre).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<T>().HasIndex(ColonneCentre);
        modelBuilder.Entity<T>().HasQueryFilter(e => CentreFiltre == null || EF.Property<Guid>(e, ColonneCentre) == CentreFiltre);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Partout où le domaine utilise Montant ou Telephone, la base stocke une valeur simple.
        configurationBuilder.Properties<Domain.ValueObjects.Montant>()
            .HaveConversion<Conversions.MontantConverter>()
            .HavePrecision(12, 0);

        configurationBuilder.Properties<Domain.ValueObjects.Telephone>()
            .HaveConversion<Conversions.TelephoneConverter>()
            .HaveMaxLength(16); // « + » et jusqu'à 15 chiffres (E.164), pour les numéros étrangers.

        // Les enums sont stockés en texte ("OrangeMoney") : lisible en base, et sans danger si on réordonne l'enum.
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
    }
}
