using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Images;

namespace Shwo.Infrastructure.Persistance.Configurations;

/// <summary>
/// Les octets des photos, à part des fiches : une liste ne lit que la date de la photo, jamais l'image.
/// Pas de clé étrangère : SujetId vise quatre tables différentes. Aucune de ces fiches n'est jamais supprimée.
/// </summary>
internal sealed class PhotoConfiguration : IEntityTypeConfiguration<Photo>
{
    public void Configure(EntityTypeBuilder<Photo> builder)
    {
        builder.ToTable("photos");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Contenu).HasColumnType("bytea").IsRequired();
        builder.Property(p => p.TypeMime).HasMaxLength(30).IsRequired();

        // Une seule photo par fiche, même si deux guichets l'importent en même temps.
        builder.HasIndex(p => p.SujetId).IsUnique();
    }
}
