using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Journal;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class EntreeJournalConfiguration : IEntityTypeConfiguration<EntreeJournal>
{
    public void Configure(EntityTypeBuilder<EntreeJournal> builder)
    {
        builder.ToTable("journal");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Auteur).HasMaxLength(EntreeJournal.LongueurMaxAuteur).IsRequired();
        builder.Property(e => e.Texte).HasMaxLength(EntreeJournal.LongueurMaxTexte).IsRequired();

        // Le journal se lit toujours du plus récent au plus ancien, dans un centre.
        builder.HasIndex(ShwoDbContext.ColonneCentre, nameof(EntreeJournal.Le));
    }
}
