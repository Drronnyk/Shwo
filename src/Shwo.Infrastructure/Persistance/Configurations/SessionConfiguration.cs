using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Examens;
using Shwo.Domain.Personnel;
using Shwo.Domain.Referentiel;
using Shwo.Domain.Sessions;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("sessions");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();
        builder.Ignore(s => s.DernierJourInscription);

        // Les jours tiennent dans une colonne text[] (« Monday », « Wednesday ») : une liste courte, toujours lue avec la session.
        builder.PrimitiveCollection(s => s.Jours)
            .HasField("_jours")
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .IsRequired()
            .ElementType(jour => jour.HasConversion<string>());

        builder.HasOne<Site>().WithMany().HasForeignKey(s => s.SiteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Langue>().WithMany().HasForeignKey(s => s.LangueId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Examen>().WithMany().HasForeignKey(s => s.ExamenId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Creneau>().WithMany().HasForeignKey(s => s.CreneauId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MembrePersonnel>().WithMany().HasForeignKey(s => s.EnseignantId).OnDelete(DeleteBehavior.Restrict);

        // La liste d'un site ne montre d'habitude que les sessions pas encore finies.
        builder.HasIndex(s => new { s.SiteId, s.DateFin });
    }
}

internal sealed class CreneauConfiguration : IEntityTypeConfiguration<Creneau>
{
    public void Configure(EntityTypeBuilder<Creneau> builder)
    {
        builder.ToTable("creneaux");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.Nom).HasMaxLength(Creneau.LongueurMaxNom).IsRequired();
    }
}

internal sealed class ExamenConfiguration : IEntityTypeConfiguration<Examen>
{
    public void Configure(EntityTypeBuilder<Examen> builder)
    {
        builder.ToTable("examens");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();
        builder.Property(e => e.Nom).HasMaxLength(Examen.LongueurMaxNom).IsRequired();
        builder.Property(e => e.Organisme).HasMaxLength(Examen.LongueurMaxOrganisme);
        builder.HasOne<Langue>().WithMany().HasForeignKey(e => e.LangueId).OnDelete(DeleteBehavior.Restrict);
    }
}
