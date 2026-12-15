using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Centres;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class CentreConfiguration : IEntityTypeConfiguration<Centre>
{
    public void Configure(EntityTypeBuilder<Centre> builder)
    {
        builder.ToTable("centres");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Nom).HasMaxLength(Centre.LongueurMaxNom).IsRequired();
        builder.Property(c => c.Adresse).HasMaxLength(Centre.LongueurMaxAdresse);
        builder.Property(c => c.Email).HasMaxLength(Centre.LongueurMaxEmail);
        builder.Property(c => c.MentionsRecu).HasMaxLength(Centre.LongueurMaxMentionsRecu);
        builder.Property(c => c.CreeLe).IsRequired();
        builder.Property(c => c.Actif).IsRequired();
    }
}
