using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Shwo.Domain.Apprenants;
using Shwo.Domain.Referentiel;

namespace Shwo.Infrastructure.Persistance.Configurations;

internal sealed class ApprenantConfiguration : IEntityTypeConfiguration<Apprenant>
{
    public void Configure(EntityTypeBuilder<Apprenant> builder)
    {
        builder.ToTable("apprenants");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Nom).HasMaxLength(Apprenant.LongueurMaxNom).IsRequired();
        builder.Property(a => a.Prenom).HasMaxLength(Apprenant.LongueurMaxNom).IsRequired();
        builder.Property(a => a.Telephone).IsRequired();
        builder.Property(a => a.Email).HasMaxLength(Apprenant.LongueurMaxEmail);
        // Une adresse ne sert qu'une fois sur la plateforme : la base le garantit aussi, même entre deux centres.
        // Partiel : plusieurs apprenants sans adresse (NULL) restent possibles. Le domaine range les adresses en minuscules.
        builder.HasIndex(a => a.Email).IsUnique().HasFilter("\"Email\" IS NOT NULL");

        builder.HasOne<Site>().WithMany().HasForeignKey(a => a.SiteId).OnDelete(DeleteBehavior.Restrict);

        // Pas unique : des frères et sœurs peuvent partager un numéro. L'index accélère la recherche (US-05).
        builder.HasIndex(a => a.Telephone);
        builder.HasIndex(a => new { a.Nom, a.Prenom });
    }
}
