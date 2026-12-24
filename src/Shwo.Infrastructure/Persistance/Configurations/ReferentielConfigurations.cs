using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Referentiel;
using Shwo.Domain.ValueObjects;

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
        builder.Property(s => s.Pays).HasMaxLength(2).IsFixedLength().IsRequired();
        builder.Property(s => s.Adresse).HasMaxLength(Site.LongueurMaxAdresse);
        builder.Property(s => s.Actif).IsRequired();

        // Le responsable est un membre du personnel du centre ; jamais supprimé (on le désactive), d'où Restrict.
        builder.HasOne<Domain.Personnel.MembrePersonnel>().WithMany().HasForeignKey(s => s.ResponsableId).OnDelete(DeleteBehavior.Restrict);

        // La position tient dans deux colonnes de la table sites, vides ensemble tant que le site n'est pas placé.
        builder.OwnsOne(s => s.Position, position =>
        {
            position.Property(p => p.Latitude).HasColumnName("Latitude").HasPrecision(8, PositionGeographique.Decimales);
            position.Property(p => p.Longitude).HasColumnName("Longitude").HasPrecision(9, PositionGeographique.Decimales);
        });

        // Les horaires appartiennent au site : une table à part, un jour au plus par site.
        builder.OwnsMany(s => s.Horaires, horaires =>
        {
            horaires.ToTable("sites_horaires");
            horaires.WithOwner().HasForeignKey("SiteId");
            horaires.HasKey("SiteId", nameof(HoraireOuverture.Jour));
            horaires.Property(h => h.Ouverture).IsRequired();
            horaires.Property(h => h.Fermeture).IsRequired();
            horaires.Ignore(h => h.RangDansLaSemaine);
        });
        builder.Navigation(s => s.Horaires).HasField("_horaires").UsePropertyAccessMode(PropertyAccessMode.Field);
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
        builder.Property(l => l.FraisInscription).IsRequired();
        // Un code par centre : deux centres peuvent enseigner l'anglais (« en »), pas un centre deux fois.
        builder.HasIndex(ShwoDbContext.ColonneCentre, nameof(Langue.Code)).IsUnique();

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
            niveaux.Property(n => n.Description).HasMaxLength(NiveauLangue.LongueurMaxDescription);

            // Une colonne uuid[], comme les sites ouverts. Vide pour les niveaux d'avant ce réglage.
            niveaux.PrimitiveCollection(n => n.LivresCompris)
                .HasField("_livresCompris")
                .UsePropertyAccessMode(PropertyAccessMode.Field)
                .IsRequired();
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
        builder.Property(t => t.Prix).IsRequired();

        // Clés étrangères sans propriété de navigation : les agrégats se référencent par Id.
        builder.HasOne<Langue>().WithMany().HasForeignKey(t => t.LangueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Site>().WithMany().HasForeignKey(t => t.SiteId).OnDelete(DeleteBehavior.Restrict);

        // Un seul tarif par langue, par niveau et par site.
        builder.HasIndex(t => new { t.LangueId, t.Niveau, t.SiteId }).IsUnique();
    }
}
