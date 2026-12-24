using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Documents;
using Shwo.Domain.Referentiel;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("documents");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();
        builder.Property(d => d.Titre).HasMaxLength(Document.LongueurMaxTitre).IsRequired();
        builder.Property(d => d.Prix).IsRequired();
        builder.HasOne<Langue>().WithMany().HasForeignKey(d => d.LangueId).OnDelete(DeleteBehavior.Restrict);

        // Le stock de chaque site est chargé avec le document : on en a besoin pour le modifier.
        builder.HasMany(d => d.Stocks).WithOne().HasForeignKey("DocumentId").IsRequired().OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(d => d.Stocks).UsePropertyAccessMode(PropertyAccessMode.Field).AutoInclude();

        // L'historique grandit sans fin : il n'est jamais chargé avec le document. Un mouvement ajouté
        // à la liste est tout de même enregistré, et l'historique se lit à part (IDocumentDepot.ListerMouvementsAsync).
        builder.HasMany(d => d.Mouvements).WithOne().HasForeignKey("DocumentId").IsRequired().OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(d => d.Mouvements).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class StockDocumentConfiguration : IEntityTypeConfiguration<StockDocument>
{
    public void Configure(EntityTypeBuilder<StockDocument> builder)
    {
        builder.ToTable("documents_stocks", t => t.HasCheckConstraint("CK_documents_stocks_quantite", "\"Quantite\" >= 0"));
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.HasOne<Site>().WithMany().HasForeignKey(s => s.SiteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex("DocumentId", nameof(StockDocument.SiteId)).IsUnique();

        // La colonne système xmin de PostgreSQL change à chaque écriture de la ligne : si deux guichets touchent
        // le même stock en même temps, le second enregistrement est refusé au lieu d'écraser le premier.
        builder.Property<uint>("Version").IsRowVersion();
    }
}

internal sealed class MouvementStockConfiguration : IEntityTypeConfiguration<MouvementStock>
{
    public void Configure(EntityTypeBuilder<MouvementStock> builder)
    {
        builder.ToTable("documents_mouvements");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.HasOne<Site>().WithMany().HasForeignKey(m => m.SiteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex("DocumentId", nameof(MouvementStock.SiteId), nameof(MouvementStock.Le));

        // Une sortie pour vente (ou son retour) pointe vers la vente : on retrouve le reçu depuis l'historique.
        builder.HasOne<Shwo.Domain.Inscriptions.VenteDocument>().WithMany().HasForeignKey(m => m.VenteId).OnDelete(DeleteBehavior.Restrict);

        // De même, une remise pointe vers le livre compris de l'inscription.
        builder.HasOne<Shwo.Domain.Inscriptions.LivreCompris>().WithMany().HasForeignKey(m => m.LivreComprisId).OnDelete(DeleteBehavior.Restrict);
    }
}
