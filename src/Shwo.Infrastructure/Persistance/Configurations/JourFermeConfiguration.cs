using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Calendrier;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class JourFermeConfiguration : IEntityTypeConfiguration<JourFerme>
{
    public void Configure(EntityTypeBuilder<JourFerme> builder)
    {
        builder.ToTable("jours_fermes");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).ValueGeneratedNever();
        builder.Property(j => j.Nom).HasMaxLength(JourFerme.LongueurMaxNom).IsRequired();
    }
}
