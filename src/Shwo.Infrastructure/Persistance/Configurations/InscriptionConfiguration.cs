using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Documents;
using Shwo.Domain.Inscriptions;
using Shwo.Domain.Referentiel;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class InscriptionConfiguration : IEntityTypeConfiguration<Inscription>
{
    public void Configure(EntityTypeBuilder<Inscription> builder)
    {
        builder.ToTable("inscriptions");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();
        builder.Property(i => i.Prix).IsRequired();
        builder.Property(i => i.FraisInscription).IsRequired();
        builder.Property(i => i.AvanceRecue).IsRequired();
        builder.Property(i => i.AvanceReportee).IsRequired();
        builder.HasOne<Inscription>().WithMany().HasForeignKey(i => i.PrecedenteId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(i => i.MotifAnnulation).HasMaxLength(Paiement.LongueurMaxMotif);

        builder.HasOne<Apprenant>().WithMany().HasForeignKey(i => i.ApprenantId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Site>().WithMany().HasForeignKey(i => i.SiteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Langue>().WithMany().HasForeignKey(i => i.LangueId).OnDelete(DeleteBehavior.Restrict);

        // Null pour les inscriptions d'avant les sessions. L'index sert aussi à compter les places prises.
        builder.HasOne<Domain.Sessions.Session>().WithMany().HasForeignKey(i => i.SessionId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(i => i.Examen).HasMaxLength(Domain.Examens.Examen.LongueurMaxNom);

        // Valeurs calculées par le domaine : jamais stockées.
        builder.Ignore(i => i.TotalDu);
        builder.Ignore(i => i.TotalPaye);
        builder.Ignore(i => i.TotalRegle);
        builder.Ignore(i => i.ResteAPayer);
        builder.Ignore(i => i.Avance);

        // Les échéances et les paiements appartiennent à l'agrégat : EF passe par les champs privés
        // _echeances et _paiements, et les supprime avec l'inscription.
        builder.HasMany(i => i.Echeances).WithOne().HasForeignKey("InscriptionId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Echeances).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();

        builder.HasMany(i => i.Paiements).WithOne().HasForeignKey("InscriptionId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Paiements).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();

        // Les documents vendus aussi : ils s'enregistrent et se relisent avec l'inscription.
        // Facultatif côté vente : une vente au comptoir n'a pas d'inscription (voir VenteComptoirConfiguration).
        builder.HasMany(i => i.Ventes).WithOne().HasForeignKey("InscriptionId").IsRequired(false).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.Ventes).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();

        builder.HasMany(i => i.LivresCompris).WithOne().HasForeignKey("InscriptionId").IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(i => i.LivresCompris).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();

        builder.HasIndex(i => new { i.SiteId, i.Statut });
    }
}

internal sealed class LivreComprisConfiguration : IEntityTypeConfiguration<LivreCompris>
{
    public void Configure(EntityTypeBuilder<LivreCompris> builder)
    {
        builder.ToTable("inscriptions_livres");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.Titre).IsRequired().HasMaxLength(LivreCompris.LongueurMaxTitre);
        builder.HasOne<Document>().WithMany().HasForeignKey(l => l.DocumentId).OnDelete(DeleteBehavior.Restrict);

        // Un même livre n'est promis qu'une fois par inscription.
        builder.HasIndex("InscriptionId", nameof(LivreCompris.DocumentId)).IsUnique();
    }
}

internal sealed class EcheanceConfiguration : IEntityTypeConfiguration<Echeance>
{
    public void Configure(EntityTypeBuilder<Echeance> builder)
    {
        builder.ToTable("echeances");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.MontantDu).IsRequired();
        builder.HasIndex("InscriptionId", nameof(Echeance.Type), nameof(Echeance.Numero)).IsUnique();
    }
}

internal sealed class PaiementConfiguration : IEntityTypeConfiguration<Paiement>
{
    public void Configure(EntityTypeBuilder<Paiement> builder)
    {
        builder.ToTable("paiements");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Montant).IsRequired();
        builder.Property(p => p.Reference).HasMaxLength(Paiement.LongueurMaxReference);
        builder.Property(p => p.MotifAnnulation).HasMaxLength(Paiement.LongueurMaxMotif);
        builder.Property(p => p.EncaissePar).HasMaxLength(Paiement.LongueurMaxEncaissePar);
        builder.HasIndex(p => p.Reference);

        // Le numéro est attribué par ShwoDbContext à l'enregistrement, centre par centre (1, 2, 3…),
        // dans la même transaction que le paiement : pas de trou, pas de doublon, même à deux guichets.
        builder.Property(p => p.NumeroRecu).IsRequired();
        builder.HasIndex(ShwoDbContext.ColonneCentre, nameof(Paiement.NumeroRecu)).IsUnique();
    }
}

internal sealed class VenteDocumentConfiguration : IEntityTypeConfiguration<VenteDocument>
{
    public void Configure(EntityTypeBuilder<VenteDocument> builder)
    {
        // Vendu dans un dossier ou au comptoir : toujours l'un des deux.
        builder.ToTable("ventes_documents", table => table.HasCheckConstraint(
            "CK_ventes_documents_origine", $"(\"InscriptionId\" IS NULL) <> (\"{VenteComptoirConfiguration.CleVente}\" IS NULL)"));
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).ValueGeneratedNever();
        builder.Property(v => v.Titre).IsRequired().HasMaxLength(VenteDocument.LongueurMaxTitre);
        builder.Property(v => v.PrixUnitaire).IsRequired();
        builder.Property(v => v.Montant).IsRequired();
        builder.Property(v => v.Reference).HasMaxLength(Paiement.LongueurMaxReference);
        builder.Property(v => v.MotifAnnulation).HasMaxLength(Paiement.LongueurMaxMotif);
        builder.Property(v => v.EncaissePar).HasMaxLength(Paiement.LongueurMaxEncaissePar);
        builder.HasIndex(v => v.Reference);

        // Un document déjà vendu ne se supprime pas : ses reçus doivent rester lisibles.
        builder.HasOne<Document>().WithMany().HasForeignKey(v => v.DocumentId).OnDelete(DeleteBehavior.Restrict);

        // SetNull : l'inscription supprime ses paiements et ses ventes en cascade, sans ordre garanti.
        builder.HasOne<Paiement>().WithMany().HasForeignKey(v => v.PaiementId).OnDelete(DeleteBehavior.SetNull);

        // Même compteur que les paiements (voir ShwoDbContext) : un numéro de reçu ne sert qu'une fois dans le centre.
        builder.Property(v => v.NumeroRecu).IsRequired();
        builder.HasIndex(ShwoDbContext.ColonneCentre, nameof(VenteDocument.NumeroRecu)).IsUnique();
    }
}
