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
        builder.Property(l => l.Drapeau).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.Property(l => l.Couleur).HasMaxLength(7).IsFixedLength().IsRequired();
        builder.Property(l => l.Description).HasMaxLength(Langue.LongueurMaxDescription);
        builder.Property(l => l.NombreEcheances).IsRequired();
        builder.HasIndex(l => l.Code).IsUnique();

        // Les sites ouverts tiennent dans une colonne uuid[], comme les langues d'un enseignant.
        builder.PrimitiveCollection(l => l.SitesActifs)
            .HasField("_sitesActifs")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired();

        // Les niveaux appartiennent à la langue : une table à part, lue et supprimée avec elle.
        builder.OwnsMany(l => l.Niveaux, niveaux =>
        {
            niveaux.ToTable("langues_niveaux");
            niveaux.WithOwner().HasForeignKey("LangueId");
            niveaux.HasKey("LangueId", nameof(NiveauLangue.Niveau));
            niveaux.Property(n => n.DureeSemaines).IsRequired();
        });
        builder.Navigation(l => l.Niveaux).HasField("_niveaux").UsePropertyAccessMode(PropertyAccessMode.Field);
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

        // Clés étrangères sans propriété de navigation : les agrégats se référencent par Id.
        builder.HasOne<Langue>().WithMany().HasForeignKey(t => t.LangueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Site>().WithMany().HasForeignKey(t => t.SiteId).OnDelete(DeleteBehavior.Restrict);

        // Un seul tarif par langue, par niveau et par site.
        builder.HasIndex(t => new { t.LangueId, t.Niveau, t.SiteId }).IsUnique();
    }
}

internal sealed class ParametresCentreConfiguration : IEntityTypeConfiguration<ParametresCentre>
{
    public void Configure(EntityTypeBuilder<ParametresCentre> builder)
    {
        builder.ToTable("parametres_centre");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.FraisInscription).IsRequired();
    }
}
