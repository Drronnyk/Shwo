using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Referentiel;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class SiteConfiguration : IEntityTypeConfiguration<Site>
{
    public void Configure(EntityTypeBuilder<Site> builder)
    {
        builder.ToTable("sites");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Property(s => s.Nom).HasMaxLength(Site.LongueurMaxNom).IsRequired();
        builder.Property(s => s.Ville).HasMaxLength(Site.LongueurMaxVille).IsRequired();
    }
}

internal sealed class LangueConfiguration : IEntityTypeConfiguration<Langue>
{
    public void Configure(EntityTypeBuilder<Langue> builder)
    {
        builder.ToTable("langues");
        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();
        builder.Property(l => l.Nom).HasMaxLength(Langue.LongueurMaxNom).IsRequired();
        builder.Property(l => l.Code).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.HasIndex(l => l.Code).IsUnique();
    }
}

internal sealed class TarifConfiguration : IEntityTypeConfiguration<Tarif>
{
    public void Configure(EntityTypeBuilder<Tarif> builder)
    {
        builder.ToTable("tarifs");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();
        builder.Property(t => t.Mensualite).IsRequired();
        builder.Property(t => t.FraisInscription).IsRequired();

        // Clé étrangère vers la langue, sans propriété de navigation : les agrégats se référencent par Id.
        builder.HasOne<Langue>().WithMany().HasForeignKey(t => t.LangueId).OnDelete(DeleteBehavior.Restrict);

        // Un seul tarif par langue et par niveau.
        builder.HasIndex(t => new { t.LangueId, t.Niveau }).IsUnique();
    }
}
