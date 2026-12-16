using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class MembrePersonnelConfiguration : IEntityTypeConfiguration<MembrePersonnel>
{
    public void Configure(EntityTypeBuilder<MembrePersonnel> builder)
    {
        builder.ToTable("membres_personnel");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();
        builder.Property(m => m.Nom).HasMaxLength(MembrePersonnel.LongueurMaxNom).IsRequired();
        builder.Property(m => m.Prenom).HasMaxLength(MembrePersonnel.LongueurMaxNom).IsRequired();
        builder.Property(m => m.Telephone).IsRequired();
        builder.Property(m => m.Email).HasMaxLength(MembrePersonnel.LongueurMaxEmail);
        // Une adresse ne sert qu'une fois sur la plateforme ; plusieurs membres sans adresse restent possibles.
        builder.HasIndex(m => m.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");

        // Les langues tiennent dans une colonne uuid[] : une liste courte, toujours lue avec le membre,
        // qui ne justifie pas une table de liaison. EF passe par le champ privé, la propriété est en lecture seule.
        builder.PrimitiveCollection(m => m.LanguesEnseignees)
            .HasField("_languesEnseignees")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired();

        builder.OwnsMany(m => m.NiveauxEnseignes, niveaux =>
        {
            niveaux.ToTable("membres_personnel_niveaux");
            niveaux.WithOwner().HasForeignKey("MembrePersonnelId");
            niveaux.HasKey("MembrePersonnelId", nameof(NiveauEnseigne.LangueId), nameof(NiveauEnseigne.Niveau));
        });
        builder.Navigation(m => m.NiveauxEnseignes).HasField("_niveauxEnseignes").UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasOne<Site>().WithMany().HasForeignKey(m => m.SiteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(m => new { m.Nom, m.Prenom });
    }
}
